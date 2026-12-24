import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, coverageTotals, currentUser } from '../../../../testing/fixtures';
import { SidebarService } from '../../../../services/sidebar.service';
import { loadSession } from '../../../../testing/session';
import { ProjectDetail, TrendPoint } from '../../models/project.model';
import { ProjectPageComponent } from './project-page.component';

describe('ProjectPageComponent', () => {
  let http: HttpTestingController;

  const detail: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [
      {
        id: 'b-main',
        name: 'main',
        isMain: true,
        analysisCount: 2,
        latestAnalysis: analysisSummary({ id: 'a2' }),
      },
      {
        id: 'b-pr',
        name: 'feature/x',
        isMain: false,
        analysisCount: 1,
        latestAnalysis: analysisSummary({ id: 'a3', branchId: 'b-pr', gate: 'Failed' }),
      },
    ],
    ruleStates: {},
    ruleSettings: {},
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    branch?: string,
    trend: TrendPoint[] = [],
    project: ProjectDetail = detail,
  ): Promise<ComponentFixture<ProjectPageComponent>> {
    const fixture = TestBed.createComponent(ProjectPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('branch', branch);
    fixture.detectChanges();
    TestBed.tick();
    const projectRequest = http.expectOne((r) => r.url === '/api/projects/p1');
    expect(projectRequest.request.params.get('branch')).toBe(branch ?? null);
    projectRequest.flush(project);
    // The history request follows the project response; let it go out, but leave it to the
    // test to answer (whenStable() would wait for it).
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    for (const request of http.match((r) => r.url.endsWith('/trend'))) {
      expect(request.request.params.get('limit')).toBe('30');
      request.flush(trend);
    }
    return fixture;
  }

  it('explains how to run a first scan while the project has none', async () => {
    const fixture = await render(undefined, [], { ...detail, branches: [] });
    await fixture.whenStable();
    const card = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="first-scan"]',
    )!;

    expect(card.querySelector('h2')?.textContent).toContain('No analyses yet');
    expect(card.textContent).toContain('LYDIUS_TOKEN');
    const code = () => card.querySelector('pre')?.textContent;
    expect(code()).toContain(`LYDIUS_SERVER_URL: ${location.origin}`);

    [...card.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Other')!.click();
    await fixture.whenStable();
    expect(code()).toContain(`lydius scan --path . --server ${location.origin}`);
    expect(card.querySelector('[aria-label="Copy the CI configuration"]')).not.toBeNull();
  });

  it('shows the latest analyses of the main branch by default', async () => {
    const fixture = await render();

    const request = http.expectOne((r) => r.url === '/api/branches/b-main/analyses');
    expect(request.request.params.get('page')).toBe('1');
    request.flush({
      items: [analysisSummary({ id: 'a2' }), analysisSummary({ id: 'a1', commitSha: 'fedcba987' })],
      total: 2,
      page: 1,
      pageSize: 20,
    });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h2')?.textContent).toContain('main');
    const all = [...element.querySelectorAll('a')].find((a) => a.textContent?.includes('All 2'));
    expect(all?.getAttribute('href')).toBe('/projects/p1/analyses');
    const links = Array.from(element.querySelectorAll('tbody a')).map((a) =>
      a.getAttribute('href'),
    );
    expect(links).toEqual(['/projects/p1/analyses/a2', '/projects/p1/analyses/a1']);
    expect(element.textContent).toContain('fedcba9');
  });

  it('marks merge request scans in the history and links to the merge request view', async () => {
    const fixture = await render();

    http
      .expectOne((r) => r.url === '/api/branches/b-main/analyses')
      .flush({
        items: [
          analysisSummary({
            id: 'a2',
            mergeRequestId: '12',
            targetBranch: 'develop',
            mergeRequestTitle: 'Fix login bug',
          }),
        ],
        total: 1,
        page: 1,
        pageSize: 20,
      });
    await fixture.whenStable();

    const row = (fixture.nativeElement as HTMLElement).querySelector('tbody tr');
    expect(row?.textContent).toContain('MR 12 → develop');
    const mrLink = row?.querySelector('a[href="/projects/p1/merge-requests/12"]');
    expect(mrLink).toBeTruthy();
    expect(mrLink?.getAttribute('title')).toContain('Fix login bug');
  });

  it('follows the branch query parameter', async () => {
    const fixture = await render('feature/x');

    http
      .expectOne((r) => r.url === '/api/branches/b-pr/analyses')
      .flush({
        items: [],
        total: 0,
        page: 1,
        pageSize: 20,
      });
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('h2')?.textContent).toContain(
      'feature/x',
    );
  });

  it('puts the selected branch in the query string', async () => {
    const fixture = await render();
    http
      .expectOne((r) => r.url === '/api/branches/b-main/analyses')
      .flush({
        items: [],
        total: 0,
        page: 1,
        pageSize: 20,
      });
    await fixture.whenStable();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const select = (fixture.nativeElement as HTMLElement).querySelector('select')!;
    select.value = 'feature/x';
    select.dispatchEvent(new Event('change'));

    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { branch: 'feature/x', page: null },
      queryParamsHandling: 'merge',
    });
  });

  it('offers to show older branches when some are outside the active window', async () => {
    const fixture = TestBed.createComponent(ProjectPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush({
      ...detail,
      totalBranchCount: 5,
      effectiveBranchWindowDays: 30,
    });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    for (const request of http.match((r) => r.url.endsWith('/trend'))) {
      request.flush([]);
    }
    flushHistory();
    await fixture.whenStable();

    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const checkbox = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'input[type="checkbox"]',
    )!;
    expect(checkbox.closest('label')?.textContent).toContain('Show older (3)');

    checkbox.click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { allBranches: true },
      queryParamsHandling: 'merge',
    });
  });

  it('requests all branches when allBranches query input is true', async () => {
    const fixture = TestBed.createComponent(ProjectPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('allBranches', 'true');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1?includeAllBranches=true').flush(detail);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    for (const request of http.match((r) => r.url.endsWith('/trend'))) {
      request.flush([]);
    }
    flushHistory();
    await fixture.whenStable();

    const checkbox = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'input[type="checkbox"]',
    )!;
    expect(checkbox.checked).toBe(true);
  });

  function flushHistory(branchId = 'b-main'): void {
    http
      .expectOne((r) => r.url === `/api/branches/${branchId}/analyses`)
      .flush({ items: [], total: 0, page: 1, pageSize: 20 });
  }

  it('links the issue panels to the latest analysis tabs', async () => {
    const fixture = await render('feature/x');
    flushHistory('b-pr');
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const codePanel = element.querySelector('[data-testid="panel-code"]')!;
    const codeLinks = [...codePanel.querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(codeLinks).toEqual([
      '/projects/p1/analyses/a3?tab=findings',
      '/projects/p1/analyses/a3?tab=findings',
      '/projects/p1/analyses/a3?tab=findings&newOnly=true',
      '/projects/p1/analyses/a3?tab=findings&existingOnly=true',
      '/projects/p1/analyses/a3?tab=fixed&category=code',
      '/projects/p1/analyses/a3?tab=findings&dismissed=only',
    ]);
    const open = [...element.querySelectorAll('a')].find((a) =>
      a.textContent?.includes('Open analysis'),
    );
    expect(open?.getAttribute('href')).toBe('/projects/p1/analyses/a3');
  });

  it('splits the latest analysis by severity, each part opening the issues tab', async () => {
    const trend: TrendPoint[] = [
      {
        analysis: analysisSummary({ id: 'a2' }),
        severities: [
          { severity: 'High', count: 2 },
          { severity: 'Low', count: 1 },
        ],
      },
    ];
    const fixture = await render(undefined, trend);
    flushHistory();
    await fixture.whenStable();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const high = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      'button[aria-label^="High: 2"]',
    );
    high?.click();

    expect(navigate).toHaveBeenCalledWith(['/projects', 'p1', 'issues'], {
      queryParams: { branch: null, severity: 'High' },
    });
  });

  it('shows the dependency advisories apart, each severity opening the advisories list', async () => {
    const withAdvisories = analysisSummary({
      id: 'a2',
      newIssues: 1,
      existingIssues: 2,
      advisoryNewIssues: 1,
      advisoryExistingIssues: 2,
    });
    const project: ProjectDetail = {
      ...detail,
      branches: [{ ...detail.branches[0], latestAnalysis: withAdvisories }, detail.branches[1]],
    };
    const trend: TrendPoint[] = [
      {
        analysis: withAdvisories,
        severities: [{ severity: 'Low', count: 1 }],
        advisorySeverities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
        ],
      },
    ];
    const fixture = await render(undefined, trend, project);
    flushHistory();
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    expect(element.textContent).toContain('Dependency advisories 3· 1 new· 2 existing');
    expect(element.textContent).toContain('All 3 advisories');
    element.querySelector<HTMLButtonElement>('button[aria-label^="Critical: 1"]')?.click();

    expect(navigate).toHaveBeenCalledWith(['/projects', 'p1', 'issues'], {
      queryParams: { branch: null, category: 'advisories', severity: 'Critical' },
    });
  });

  it('links admins to the settings page', async () => {
    await loadSession(http, currentUser());
    const fixture = await render();
    flushHistory();
    await fixture.whenStable();

    const link = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')].find(
      (a) => a.textContent?.trim() === 'Project settings',
    );
    expect(link?.getAttribute('href')).toBe('/settings/projects/p1');
  });

  it("names the project's menu in the sidebar", async () => {
    const setTitle = vi.spyOn(TestBed.inject(SidebarService), 'setTitle');
    const fixture = await render('feature/x');
    flushHistory('b-pr');
    await fixture.whenStable();

    expect(setTitle).toHaveBeenCalledWith('/projects/p1', 'alpha');
    expect((fixture.nativeElement as HTMLElement).querySelector('nav:not(.breadcrumb)')).toBeNull();
  });

  it('shows no settings link to other users', async () => {
    await loadSession(http, currentUser({ isAdmin: false }));
    const fixture = await render();
    flushHistory();
    await fixture.whenStable();

    const links = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')];
    expect(links.some((a) => a.textContent?.trim() === 'Project settings')).toBe(false);
  });

  it('charts the issues of the latest analyses by severity', async () => {
    const fixture = await render(undefined, [
      {
        analysis: analysisSummary({ id: 'a1', createdAt: '2026-11-28T10:00:00Z' }),
        severities: [{ severity: 'High', count: 2 }],
      },
      {
        analysis: analysisSummary({ id: 'a2', createdAt: '2026-11-30T10:00:00Z', gate: 'Failed' }),
        severities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
        ],
      },
    ]);
    flushHistory();
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Issues over the latest analyses');
    const rows = [...element.querySelectorAll('app-column-chart tbody tr')].map((r) =>
      [...r.querySelectorAll('td')].map((c) => c.textContent?.trim()),
    );
    // Critical, High, Medium, Low, Info, Total.
    expect(rows).toEqual([
      ['0', '2', '0', '0', '0', '2'],
      ['1', '2', '0', '0', '0', '3'],
    ]);
    expect(element.querySelectorAll('app-column-chart path')).toHaveLength(3);
  });

  it('leaves the chart out until a branch has two analyses', async () => {
    const fixture = await render(undefined, [
      { analysis: analysisSummary({ id: 'a1' }), severities: [] },
    ]);
    flushHistory();
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('app-column-chart')).toBeNull();
  });

  it('charts the line coverage of the analyses that uploaded coverage', async () => {
    const fixture = await render(undefined, [
      {
        analysis: analysisSummary({
          id: 'a0',
          createdAt: '2026-11-26T10:00:00Z',
          coverage: coverageTotals({ linePercent: 72.5 }),
        }),
        severities: [],
      },
      {
        analysis: analysisSummary({ id: 'a1', createdAt: '2026-11-28T10:00:00Z' }),
        severities: [],
      },
      {
        analysis: analysisSummary({
          id: 'a2',
          createdAt: '2026-11-30T10:00:00Z',
          coverage: coverageTotals({ linePercent: 80, branchPercent: 60 }),
        }),
        severities: [],
      },
    ]);
    flushHistory();
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const chart = element.querySelector('app-line-chart')!;
    expect(element.textContent).toContain('Coverage over time');
    const rows = [...chart.querySelectorAll('tbody tr td')].map((c) => c.textContent?.trim());
    expect(rows).toEqual(['72.5%', '80%']);
    expect(chart.querySelector('text.font-semibold')?.textContent?.trim()).toBe('80%');
    // The axis starts zoomed to the values; a click on it shows 0–100%.
    const ticks = () =>
      [...chart.querySelectorAll('svg > text[text-anchor="end"]')].map((t) =>
        t.textContent?.trim(),
      );
    expect(ticks()).toEqual(['72%', '74%', '76%', '78%', '80%']);
    chart.querySelector<HTMLButtonElement>('button[aria-pressed]')!.click();
    await fixture.whenStable();
    expect(ticks()).toEqual(['0%', '25%', '50%', '75%', '100%']);

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const svg = chart.querySelector('svg')!;
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'End' }));
    svg.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(navigate).toHaveBeenCalledWith(['/projects', 'p1', 'analyses', 'a2']);
  });

  it('leaves the coverage chart out until two analyses uploaded coverage', async () => {
    const fixture = await render(undefined, [
      { analysis: analysisSummary({ id: 'a1' }), severities: [] },
      {
        analysis: analysisSummary({ id: 'a2', coverage: coverageTotals() }),
        severities: [],
      },
    ]);
    flushHistory();
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('app-column-chart')).not.toBeNull();
    expect(element.querySelector('app-line-chart')).toBeNull();
  });

  it('aggregates code issues, code smells, hotspots and advisories in the trend chart', async () => {
    const fixture = await render(undefined, [
      {
        analysis: analysisSummary({ id: 'a1', commitSha: '1111111' }),
        severities: [{ severity: 'High', count: 1 }],
        codeSmellSeverities: [{ severity: 'Low', count: 3 }],
      },
      {
        analysis: analysisSummary({ id: 'a2', commitSha: '2222222' }),
        severities: [{ severity: 'High', count: 2 }],
        codeSmellSeverities: [{ severity: 'Low', count: 4 }],
        hotspotSeverities: [{ severity: 'High', count: 1 }],
        advisorySeverities: [{ severity: 'Critical', count: 1 }],
      },
    ]);
    flushHistory();
    await fixture.whenStable();

    const chart = (fixture.nativeElement as HTMLElement).querySelector('app-column-chart')!;
    const rows = [...chart.querySelectorAll('tbody tr')].map((tr) =>
      [...tr.querySelectorAll('td')].map((td) => td.textContent?.trim()),
    );
    // Columns are Critical, High, Medium, Low, Info, Total
    expect(rows[0]).toEqual(['0', '1', '0', '3', '0', '4']);
    expect(rows[1]).toEqual(['1', '3', '0', '4', '0', '8']);
  });

  it('says when the project cannot be loaded and loads it again on request', async () => {
    const fixture = TestBed.createComponent(ProjectPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne((r) => r.url === '/api/projects/p1')
      .flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load this project.',
    );

    element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
    TestBed.tick();
    expect(http.match((r) => r.url === '/api/projects/p1')).toHaveLength(1);
  });
});
