import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { MergeRequestList, ProjectDetail } from '../../models/project.model';
import { MergeRequestsPageComponent } from './merge-requests-page.component';

describe('MergeRequestsPageComponent', () => {
  let http: HttpTestingController;

  const project: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    disabledRules: [],
    ruleSettings: {},
  };

  const list: MergeRequestList = {
    items: [
      {
        id: '42',
        sourceBranch: 'feature/auth',
        targetBranch: 'main',
        title: 'Add SSO login',
        url: 'https://github.com/acme/alpha/pull/42',
        analysisCount: 3,
        latestAnalysis: analysisSummary({
          id: 'a9',
          branchName: 'feature/auth',
          mergeRequestId: '42',
          targetBranch: 'main',
          mergeRequestTitle: 'Add SSO login',
          mergeRequestUrl: 'https://github.com/acme/alpha/pull/42',
          gate: 'Failed',
          newIssues: 2,
          existingIssues: 1,
          fixedIssues: 1,
        }),
      },
    ],
    totalCount: 3,
    effectiveWindowDays: 30,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MergeRequestsPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    all?: string,
    response: MergeRequestList = list,
  ): Promise<ComponentFixture<MergeRequestsPageComponent>> {
    const fixture = TestBed.createComponent(MergeRequestsPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    if (all !== undefined) {
      fixture.componentRef.setInput('all', all);
    }
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush(project);
    const expectedUrl =
      all === 'true'
        ? '/api/projects/p1/merge-requests?includeAll=true'
        : '/api/projects/p1/merge-requests';
    http.expectOne((r) => r.urlWithParams === expectedUrl).flush(response);
    await fixture.whenStable();
    return fixture;
  }

  it('lists active merge requests with title, external PR/MR link, and detail link', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    const detailLink = element.querySelector<HTMLAnchorElement>(
      'tbody a[href="/projects/p1/merge-requests/42"]',
    );
    expect(detailLink?.textContent).toContain('#42: Add SSO login');

    const hostLink = element.querySelector<HTMLAnchorElement>(
      'tbody a[href="https://github.com/acme/alpha/pull/42"]',
    );
    expect(hostLink?.getAttribute('target')).toBe('_blank');
    expect(element.textContent).toContain('feature/auth → main');
    expect(element.textContent).toContain('Failed');
    expect(element.textContent).toContain('Show older (2)');
  });

  it('toggles older merge requests in the query string', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const checkbox = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'input[type="checkbox"]',
    )!;

    checkbox.click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { all: true },
      queryParamsHandling: 'merge',
    });
  });

  it('offers to reveal older merge requests when none are within the window', async () => {
    const fixture = await render(undefined, {
      items: [],
      totalCount: 2,
      effectiveWindowDays: 14,
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('No merge requests analyzed in the last 14 day(s).');
    const button = [...element.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Show 2 older merge request(s)'),
    )!;
    button.click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { all: true },
      queryParamsHandling: 'merge',
    });
  });

  it('shows empty message when a project has no merge requests at all', async () => {
    const fixture = await render(undefined, {
      items: [],
      totalCount: 0,
      effectiveWindowDays: 30,
    });

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'No merge request analyses yet',
    );
  });

  it('offers to load the project and the merge requests again when they fail', async () => {
    const fixture = TestBed.createComponent(MergeRequestsPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush('', { status: 500, statusText: 'Error' });
    http
      .expectOne('/api/projects/p1/merge-requests')
      .flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load this project.',
    );

    element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush(project);
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load the merge requests.',
    );

    element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
    TestBed.tick();
    http.expectOne('/api/projects/p1/merge-requests').flush(list);
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  describe('toolbar', () => {
    const many: MergeRequestList = {
      ...list,
      totalCount: 6,
      items: Array.from({ length: 6 }, (_, i) => ({
        ...list.items[0],
        id: `${i + 1}`,
        title: `Change ${i + 1}`,
        sourceBranch: `feature/b${i + 1}`,
        latestAnalysis: analysisSummary({
          id: `a${i}`,
          gate: i % 2 === 0 ? 'Failed' : 'Passed',
          newIssues: i,
        }),
      })),
    };

    async function renderMany(inputs: Record<string, string> = {}) {
      const fixture = TestBed.createComponent(MergeRequestsPageComponent);
      fixture.componentRef.setInput('projectId', 'p1');
      for (const [name, value] of Object.entries(inputs)) {
        fixture.componentRef.setInput(name, value);
      }
      fixture.detectChanges();
      TestBed.tick();
      http.expectOne('/api/projects/p1').flush(project);
      http.expectOne((r) => r.urlWithParams === '/api/projects/p1/merge-requests').flush(many);
      await fixture.whenStable();
      return fixture.nativeElement as HTMLElement;
    }

    const titles = (el: HTMLElement) =>
      [...el.querySelectorAll('tbody tr td:first-child a:first-child')].map((a) => a.textContent);

    it('lists the requests when the router leaves the search and filters undefined', async () => {
      const el = await renderMany({
        q: undefined as never,
        gate: undefined as never,
        order: undefined as never,
      });

      expect(titles(el)).toHaveLength(6);
    });

    it('is left out for a short list', async () => {
      const fixture = await render();

      expect((fixture.nativeElement as HTMLElement).querySelector('app-list-toolbar')).toBeNull();
    });

    it('searches, filters by gate and sorts the loaded list', async () => {
      const el = await renderMany({ q: 'change 3', order: 'title' });
      expect(titles(el)).toEqual(['#3: Change 3']);
      expect(el.textContent).toContain('1 of 6 merge requests');

      const byGate = await renderMany({ gate: 'Passed', order: 'new' });
      expect(titles(byGate)).toEqual(['#6: Change 6', '#4: Change 4', '#2: Change 2']);

      const byTitle = await renderMany({ order: 'title' });
      expect(titles(byTitle)[0]).toBe('#1: Change 1');
    });

    it('says when nothing matches and clears the filters', async () => {
      const el = await renderMany({ q: 'zzz' });
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      expect(el.textContent).toContain('No merge requests match these filters.');
      [...el.querySelectorAll('button')]
        .find((b) => b.textContent?.includes('Clear filters'))!
        .click();
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { q: null, gate: null },
        queryParamsHandling: 'merge',
      });
    });

    it('puts a chosen gate in the query string', async () => {
      const el = await renderMany();
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
      const select = el.querySelector<HTMLSelectElement>('select')!;

      select.value = 'Failed';
      select.dispatchEvent(new Event('change'));

      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { gate: 'Failed' },
        queryParamsHandling: 'merge',
      });
    });
  });
});
