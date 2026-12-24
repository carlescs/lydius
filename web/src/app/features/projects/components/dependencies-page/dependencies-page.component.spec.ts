import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, dependency } from '../../../../testing/fixtures';
import { DependencyList } from '../../models/dependency.model';
import { ProjectDetail } from '../../models/project.model';
import { DependenciesPageComponent } from './dependencies-page.component';

describe('DependenciesPageComponent', () => {
  let http: HttpTestingController;

  const detail: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    ruleStates: {},
    ruleSettings: {},
    branches: [
      {
        id: 'b-main',
        name: 'main',
        isMain: true,
        analysisCount: 1,
        latestAnalysis: analysisSummary({ id: 'a-main' }),
      },
      {
        id: 'b-pr',
        name: 'feature/x',
        isMain: false,
        analysisCount: 1,
        latestAnalysis: analysisSummary({ id: 'a-pr' }),
      },
    ],
  };

  const list: DependencyList = {
    hasGraph: true,
    items: [
      dependency({ id: 1, name: 'lodash' }),
      dependency({
        id: 2,
        name: 'minimist',
        version: '0.0.8',
        isDirect: false,
        advisories: [{ id: 'GHSA-1', severity: 'Critical', findingId: 10 }],
      }),
      dependency({ id: 3, name: 'mkdirp', dependsOn: [2] }),
      dependency({
        id: 4,
        name: 'Newtonsoft.Json',
        ecosystem: 'NuGet',
        manifestPath: 'api/packages.lock.json',
      }),
    ],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DependenciesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    inputs: Record<string, unknown> = {},
    response: DependencyList = list,
    analysisId = 'a-main',
  ): Promise<ComponentFixture<DependenciesPageComponent>> {
    const fixture = TestBed.createComponent(DependenciesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
    fixture.detectChanges();
    TestBed.tick();
    const projectRequest = http.expectOne((r) => r.url === '/api/projects/p1');
    expect(projectRequest.request.params.get('branch')).toBe(
      (inputs['branch'] as string | undefined) ?? null,
    );
    projectRequest.flush(detail);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    http.expectOne(`/api/analyses/${analysisId}/dependencies`).flush(response);
    await fixture.whenStable();
    return fixture;
  }

  const element = (fixture: ComponentFixture<DependenciesPageComponent>) =>
    fixture.nativeElement as HTMLElement;
  const gridNames = (fixture: ComponentFixture<DependenciesPageComponent>) =>
    [...element(fixture).querySelectorAll('tbody tr td:first-child .font-medium')].map(
      (e) => e.textContent,
    );

  it('lists the latest main analysis dependencies in a grid', async () => {
    const fixture = await render();

    expect(element(fixture).querySelector('h1')?.textContent).toBe('Dependencies');
    expect(element(fixture).querySelector('.breadcrumb')?.textContent).toContain('alpha');
    expect(gridNames(fixture)).toEqual(['lodash', 'minimist', 'mkdirp', 'Newtonsoft.Json']);
    expect(element(fixture).textContent).toContain('With advisories');
    const advisory = element(fixture).querySelector('tbody a');
    expect(advisory?.getAttribute('href')).toBe('/projects/p1/analyses/a-main/findings/10');
  });

  it('groups the grid by ecosystem and filters by one', async () => {
    const fixture = await render();
    const headings = () =>
      [...element(fixture).querySelectorAll('tbody th')].map((th) =>
        th.textContent?.replace(/\s+/g, ' ').trim(),
      );
    expect(headings()).toEqual(['npm 3', 'NuGet 1']);
    const chips = [...element(fixture).querySelectorAll('[aria-label=Ecosystem] button')].map((b) =>
      b.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(chips).toEqual(['All 4', 'npm 3', 'NuGet 1']);

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    element(fixture)
      .querySelectorAll<HTMLButtonElement>('[aria-label=Ecosystem] button')[2]
      .click();
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { ecosystem: 'NuGet', lockfile: null, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });

    fixture.componentRef.setInput('ecosystem', 'nuget');
    fixture.detectChanges();
    expect(gridNames(fixture)).toEqual(['Newtonsoft.Json']);
    expect(headings()).toEqual([]);
  });

  it('follows the branch, filter and sort in the query string', async () => {
    const fixture = await render({ branch: 'feature/x', q: 'm', sort: 'severity' }, list, 'a-pr');

    expect(gridNames(fixture)).toEqual(['minimist', 'mkdirp']);
  });

  it('toggles older branches in the query string', async () => {
    const fixture = TestBed.createComponent(DependenciesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush({
      ...detail,
      totalBranchCount: 4,
      effectiveBranchWindowDays: 30,
    });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    http.expectOne('/api/analyses/a-main/dependencies').flush(list);
    await fixture.whenStable();

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const checkbox = element(fixture).querySelector<HTMLInputElement>(
      'header input[type="checkbox"]',
    )!;
    expect(checkbox.closest('label')?.textContent).toContain('Show older (2)');
    checkbox.click();
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { allBranches: true },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });
  });

  it('filters by lockfile and advisories', async () => {
    const fixture = await render({ lockfile: 'api/packages.lock.json' });
    expect(gridNames(fixture)).toEqual(['Newtonsoft.Json']);

    fixture.componentRef.setInput('lockfile', undefined);
    fixture.componentRef.setInput('vulnerable', 'true');
    fixture.detectChanges();
    expect(gridNames(fixture)).toEqual(['minimist']);
  });

  it('puts the view and the search in the query string', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const tree = [...element(fixture).querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Tree',
    )!;
    tree.click();
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { view: 'tree' },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });

    const search = element(fixture).querySelector<HTMLInputElement>('input[type=search]')!;
    search.value = 'lod';
    search.dispatchEvent(new Event('input'));
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { q: 'lod', page: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  });

  it('shows the tree view', async () => {
    const fixture = await render({ view: 'tree' });

    const trees = element(fixture).querySelectorAll('[role=tree]');
    expect(trees).toHaveLength(2);
    expect(element(fixture).textContent).not.toContain('older CLI');
  });

  it('explains a missing tree for analyses from older CLIs', async () => {
    const fixture = await render({ view: 'tree' }, { ...list, hasGraph: false });

    expect(element(fixture).textContent).toContain('older CLI');
  });

  it('switches to and renders the interactive graph view', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const graphBtn = [...element(fixture).querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Graph',
    )!;
    graphBtn.click();
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { view: 'graph' },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });

    fixture.componentRef.setInput('view', 'graph');
    fixture.detectChanges();
    expect(element(fixture).querySelectorAll('g.graph-node')).toHaveLength(4);
    expect(element(fixture).querySelectorAll('line.graph-link')).toHaveLength(1);
    expect(element(fixture).textContent).not.toContain('older CLI');
  });

  it('explains a missing graph for analyses from older CLIs', async () => {
    const fixture = await render({ view: 'graph' }, { ...list, hasGraph: false });

    expect(element(fixture).textContent).toContain('older CLI');
  });

  it('shows package descriptions under the package name in the grid', async () => {
    const withDescriptions: DependencyList = {
      hasGraph: true,
      items: [
        dependency({
          id: 1,
          name: 'lodash',
          description: 'Lodash modular utilities.',
        }),
        dependency({
          id: 2,
          name: 'minimist',
          description: null,
        }),
      ],
    };

    const fixture = await render({}, withDescriptions);
    const firstCell = element(fixture).querySelector('tbody tr:first-child td:first-child')!;
    expect(firstCell.textContent).toContain('lodash');
    expect(firstCell.querySelector('p.sub')?.textContent?.trim()).toBe('Lodash modular utilities.');
    expect(firstCell.querySelector('p.sub')?.getAttribute('title')).toBe(
      'Lodash modular utilities.',
    );

    const secondCell = element(fixture).querySelector('tbody tr:nth-child(2) td:first-child')!;
    expect(secondCell.textContent).toContain('minimist');
    expect(secondCell.querySelector('p.sub')).toBeNull();
  });

  it('reloads once when pendingMetadata is true to display newly cached descriptions', async () => {
    vi.useFakeTimers();
    try {
      const fixture = TestBed.createComponent(DependenciesPageComponent);
      fixture.componentRef.setInput('projectId', 'p1');
      fixture.detectChanges();
      TestBed.tick();
      http.expectOne('/api/projects/p1').flush(detail);
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();
      http.expectOne('/api/analyses/a-main/dependencies').flush({
        hasGraph: true,
        pendingMetadata: true,
        items: [dependency({ id: 1, name: 'lodash', description: null })],
      });
      await vi.advanceTimersByTimeAsync(0);
      fixture.detectChanges();

      expect(element(fixture).querySelector('tbody p.sub')).toBeNull();

      await vi.advanceTimersByTimeAsync(2500);
      TestBed.tick();
      http.expectOne('/api/analyses/a-main/dependencies').flush({
        hasGraph: true,
        pendingMetadata: false,
        items: [
          dependency({
            id: 1,
            name: 'lodash',
            description: 'Lodash modular utilities.',
          }),
        ],
      });
      await vi.advanceTimersByTimeAsync(0);
      fixture.detectChanges();

      expect(element(fixture).querySelector('tbody p.sub')?.textContent?.trim()).toBe(
        'Lodash modular utilities.',
      );
    } finally {
      vi.useRealTimers();
    }
  });

  it('keeps the view switcher first and the filter row unchanged in every view', async () => {
    const fixture = await render();
    const toolbar = () => element(fixture).querySelector('[role="toolbar"]')!;
    const filterRow = () =>
      [...toolbar().querySelector('input[type="search"]')!.closest('.border-t')!.children]
        .map((e) => e.getAttribute('aria-label') ?? e.textContent?.replace(/\s+/g, ' ').trim())
        .join(' | ');
    const firstControl = () => toolbar().querySelector('button, input, select');
    const gridRow = filterRow();

    for (const view of ['tree', 'graph', 'grid']) {
      fixture.componentRef.setInput('view', view);
      fixture.detectChanges();
      await fixture.whenStable();

      expect(firstControl()?.closest('[aria-label="View"]')).not.toBeNull();
      expect(filterRow()).toBe(gridRow);
    }
  });

  it('uses a single unified toolbar in graph view with search, filter, and labels controls', async () => {
    const fixture = await render({ view: 'graph' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    expect(element(fixture).querySelectorAll('[role="toolbar"]')).toHaveLength(1);
    expect(element(fixture).querySelectorAll('input[type="search"]')).toHaveLength(1);

    const search = element(fixture).querySelector<HTMLInputElement>('input[type="search"]')!;
    search.value = 'mkdirp';
    search.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { q: 'mkdirp', page: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
    // Without Filter enabled, all 4 nodes stay visible and match count is shown in the unified toolbar.
    expect(element(fixture).querySelectorAll('g.graph-node')).toHaveLength(4);
    expect(element(fixture).textContent).toContain('1 match');

    const buttonByText = (text: string) =>
      [...element(fixture).querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

    const filterBtn = buttonByText('Filter');
    const depsBtn = buttonByText('Dependencies') as HTMLButtonElement;
    expect(depsBtn.disabled).toBe(true);

    filterBtn.click();
    fixture.detectChanges();
    expect(filterBtn.getAttribute('aria-pressed')).toBe('true');
    expect(depsBtn.disabled).toBe(false);
    expect(element(fixture).querySelectorAll('g.graph-node')).toHaveLength(1);

    depsBtn.click();
    fixture.detectChanges();
    expect(element(fixture).querySelectorAll('g.graph-node')).toHaveLength(2);

    const labelsBtn = buttonByText('Labels');
    expect(labelsBtn.getAttribute('aria-pressed')).toBe('false');
    labelsBtn.click();
    fixture.detectChanges();
    expect(labelsBtn.getAttribute('aria-pressed')).toBe('true');

    element(fixture).querySelector<HTMLButtonElement>('button[aria-label="Clear search"]')!.click();
    fixture.detectChanges();
    expect(element(fixture).querySelectorAll('g.graph-node')).toHaveLength(4);
  });

  it('keeps ecosystem, manifest, and branch selectors available in fullscreen graph mode', async () => {
    const fixture = await render({ view: 'graph' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const buttonByText = (text: string) =>
      [...element(fixture).querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

    const fullScreenBtn = buttonByText('Full screen');
    expect(fullScreenBtn.getAttribute('aria-label')).toBe('Show diagram in full screen');

    fullScreenBtn.click();
    await fixture.whenStable();
    fixture.detectChanges();

    const panel = element(fixture).querySelector('[role="toolbar"]')?.parentElement as HTMLElement;
    expect(panel.classList.contains('fixed')).toBe(true);
    expect(panel.classList.contains('inset-0')).toBe(true);
    expect(document.body.style.overflow).toBe('hidden');

    // Inside the fullscreen panel, Ecosystem, Manifest, and Branch selectors are all accessible.
    expect(panel.querySelector('[aria-label="Ecosystem"]')).not.toBeNull();
    const manifestSelect = panel.querySelector<HTMLSelectElement>('select[aria-label="Manifest"]')!;
    expect(manifestSelect).not.toBeNull();
    manifestSelect.value = 'api/packages.lock.json';
    manifestSelect.dispatchEvent(new Event('change'));
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { lockfile: 'api/packages.lock.json', page: null },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });

    const branchSelect = panel.querySelector<HTMLSelectElement>('select[aria-label="Branch"]')!;
    expect(branchSelect).not.toBeNull();
    branchSelect.value = 'feature/x';
    branchSelect.dispatchEvent(new Event('change'));
    expect(navigate).toHaveBeenLastCalledWith([], {
      queryParams: { branch: 'feature/x', page: null },
      queryParamsHandling: 'merge',
      replaceUrl: false,
    });

    // Pressing Escape restores from fallback fullscreen mode.
    expect(buttonByText('Restore').getAttribute('aria-label')).toBe('Restore diagram');
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(panel.classList.contains('fixed')).toBe(false);
    expect(document.body.style.overflow).toBe('');
    expect(buttonByText('Full screen')).toBeDefined();
  });

  it('uses native Fullscreen API on the unified panel and syncs with fullscreenchange', async () => {
    const fixture = await render({ view: 'graph' });
    const panel = element(fixture).querySelector('[role="toolbar"]')?.parentElement as HTMLElement;
    const buttonByText = (text: string) =>
      [...element(fixture).querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

    let fsElement: Element | null = null;
    const origFullscreenEnabled = Object.getOwnPropertyDescriptor(document, 'fullscreenEnabled');
    const origFullscreenElement = Object.getOwnPropertyDescriptor(document, 'fullscreenElement');
    const origExitFullscreen = Object.getOwnPropertyDescriptor(document, 'exitFullscreen');

    Object.defineProperty(document, 'fullscreenEnabled', { configurable: true, value: true });
    Object.defineProperty(document, 'fullscreenElement', {
      configurable: true,
      get: () => fsElement,
    });
    const exitSpy = vi.fn(async () => {
      fsElement = null;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
    Object.defineProperty(document, 'exitFullscreen', { configurable: true, value: exitSpy });

    const requestSpy = vi.fn(async () => {
      fsElement = panel;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
    panel.requestFullscreen = requestSpy;

    try {
      buttonByText('Full screen').click();
      await fixture.whenStable();
      fixture.detectChanges();

      expect(requestSpy).toHaveBeenCalledTimes(1);
      expect(buttonByText('Restore')).toBeDefined();
      expect(panel.querySelector('select[aria-label="Manifest"]')).not.toBeNull();

      buttonByText('Restore').click();
      await fixture.whenStable();
      fixture.detectChanges();

      expect(exitSpy).toHaveBeenCalledTimes(1);
      expect(buttonByText('Full screen')).toBeDefined();
    } finally {
      if (origFullscreenEnabled) {
        Object.defineProperty(document, 'fullscreenEnabled', origFullscreenEnabled);
      } else {
        delete (document as unknown as Record<string, unknown>)['fullscreenEnabled'];
      }
      if (origFullscreenElement) {
        Object.defineProperty(document, 'fullscreenElement', origFullscreenElement);
      } else {
        delete (document as unknown as Record<string, unknown>)['fullscreenElement'];
      }
      if (origExitFullscreen) {
        Object.defineProperty(document, 'exitFullscreen', origExitFullscreen);
      } else {
        delete (document as unknown as Record<string, unknown>)['exitFullscreen'];
      }
    }
  });

  it('offers to load the dependencies again when they fail', async () => {
    const fixture = TestBed.createComponent(DependenciesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne((r) => r.url === '/api/projects/p1').flush(detail);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    http
      .expectOne('/api/analyses/a-main/dependencies')
      .flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();

    const alert = element(fixture).querySelector('[role="alert"]')!;
    expect(alert.textContent).toContain('Could not load the dependencies.');
    alert.querySelector('button')!.click();
    TestBed.tick();
    http.expectOne('/api/analyses/a-main/dependencies').flush(list);
    await fixture.whenStable();
    expect(gridNames(fixture).length).toBeGreaterThan(0);
  });

  it('says when the project cannot be loaded', async () => {
    const fixture = TestBed.createComponent(DependenciesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.url === '/api/projects/p1')
      .flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();

    expect(element(fixture).textContent).toContain('Could not load this project.');
  });
});
