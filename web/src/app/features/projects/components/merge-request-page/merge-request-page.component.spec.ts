import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary, coverageTotals } from '../../../../testing/fixtures';
import { MergeRequestSummary, ProjectDetail, TrendPoint } from '../../models/project.model';
import { SidebarService } from '../../../../services/sidebar.service';
import { MergeRequestPageComponent } from './merge-request-page.component';

describe('MergeRequestPageComponent', () => {
  let http: HttpTestingController;

  const project: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    ruleStates: {},
    ruleSettings: {},
  };

  const mr: MergeRequestSummary = {
    id: '42',
    sourceBranch: 'feature/auth',
    targetBranch: 'main',
    title: 'Add SSO login',
    url: 'https://github.com/acme/alpha/pull/42',
    analysisCount: 2,
    latestAnalysis: analysisSummary({
      id: 'a2',
      branchName: 'feature/auth',
      mergeRequestId: '42',
      targetBranch: 'main',
      gate: 'Failed',
      gateReason: '1 new critical or high issue(s).',
      newIssues: 1,
      existingIssues: 2,
      fixedIssues: 1,
      gateFailures: [
        { scope: 'New', severities: ['Critical', 'High'], category: 'All', count: 1, maxIssues: 0 },
      ],
    }),
  };

  const blocking = {
    items: [
      {
        id: 5,
        severity: 'High',
        message: 'SQL built by concatenation.',
        filePath: 'src/Orders.cs',
        line: 12,
      },
    ],
    total: 12,
    page: 1,
    pageSize: 10,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MergeRequestPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    trend: TrendPoint[] = [],
    request: MergeRequestSummary = mr,
  ): Promise<ComponentFixture<MergeRequestPageComponent>> {
    const fixture = TestBed.createComponent(MergeRequestPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('mrId', '42');
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/projects/p1').flush(project);
    http.expectOne('/api/projects/p1/merge-requests/42').flush(request);
    const historyReq = http.expectOne(
      '/api/projects/p1/merge-requests/42/analyses?page=1&pageSize=20',
    );
    historyReq.flush({
      items: [
        request.latestAnalysis,
        analysisSummary({ id: 'a1', commitSha: 'abcdef1234', mergeRequestId: '42' }),
      ],
      total: 2,
      page: 1,
      pageSize: 20,
    });
    const trendReq = http.expectOne('/api/projects/p1/merge-requests/42/trend?limit=30');
    trendReq.flush(trend);
    if (request.latestAnalysis.gateFailures?.length) {
      // Asked once the merge request is there.
      await vi.waitFor(() => {
        TestBed.tick();
        http.expectOne((r) => r.params.get('blocking') === 'true').flush(blocking);
      });
    }
    await fixture.whenStable();
    return fixture;
  }

  it('names the project menu in the sidebar after the project', async () => {
    const setTitle = vi.spyOn(TestBed.inject(SidebarService), 'setTitle');
    await render([]);

    expect(setTitle).toHaveBeenCalledWith('/projects/p1', project.name);
  });

  it('lists the issues that block it, with a link to all of them', async () => {
    const element = (await render()).nativeElement as HTMLElement;
    const list = element.querySelector('section[aria-labelledby="blocking-heading"]')!;

    expect(list.querySelector('li')?.textContent).toContain('src/Orders.cs:12');
    expect(list.querySelector('li a')?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2/findings/5?tab=blocking',
    );
    const all = list.querySelector('a[href="/projects/p1/analyses/a2?tab=blocking"]');
    expect(all?.textContent).toContain('All 12 blocking issues');
  });

  it('shows merge request title, branches, external link, and runs', async () => {
    const fixture = await render([
      { analysis: analysisSummary({ id: 'a1' }), severities: [{ severity: 'High', count: 1 }] },
      { analysis: mr.latestAnalysis, severities: [{ severity: 'High', count: 2 }] },
    ]);
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toContain('MR #42: Add SSO login');
    const hostLink = element.querySelector<HTMLAnchorElement>(
      'a[href="https://github.com/acme/alpha/pull/42"]',
    );
    expect(hostLink?.textContent).toContain('Open on GitHub');
    expect(hostLink?.getAttribute('target')).toBe('_blank');

    expect(element.querySelector('app-column-chart')).toBeTruthy();
    const runLinks = [...element.querySelectorAll('tbody tr td:first-child a')].map((a) =>
      a.getAttribute('href'),
    );
    expect(runLinks).toEqual(['/projects/p1/analyses/a2', '/projects/p1/analyses/a1']);
  });

  it('leads with the gate of the latest run and links to its blocking issues', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    const verdict = element.querySelector('[data-testid="gate-verdict"]');
    expect(verdict?.textContent).toContain('Gate failed');
    expect(verdict?.textContent).toContain('Latest run');
    expect(element.querySelector('[data-testid="blocking-link"]')?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2?tab=blocking',
    );

    // The other counts open the whole list, not the blocking issues the failed analysis opens on.
    const codePanel = element.querySelector('[data-testid="panel-code"]')!;
    const codeLinks = [...codePanel.querySelectorAll<HTMLAnchorElement>('a')].map((a) =>
      a.getAttribute('href'),
    );
    expect(codeLinks).toEqual([
      '/projects/p1/analyses/a2?tab=findings',
      '/projects/p1/analyses/a2?tab=findings',
      '/projects/p1/analyses/a2?tab=findings&newOnly=true',
      '/projects/p1/analyses/a2?tab=findings&existingOnly=true',
      '/projects/p1/analyses/a2?tab=fixed&category=code',
      '/projects/p1/analyses/a2?tab=findings&dismissed=only',
    ]);
  });

  it('counts the advisories and dismissed issues of the latest run when there are any', async () => {
    const latest = {
      ...mr.latestAnalysis,
      advisoryNewIssues: 2,
      advisoryExistingIssues: 3,
      dismissedIssues: 4,
      breakdown: {
        code: { fixed: 0, dismissed: 4 },
        codeSmells: { fixed: 0, dismissed: 0 },
        hotspots: { fixed: 0, dismissed: 0 },
        advisories: { fixed: 0, dismissed: 0 },
      },
    };
    const fixture = await render([], { ...mr, latestAnalysis: latest });
    const element = fixture.nativeElement as HTMLElement;

    const advisories = element.querySelector('[data-testid="panel-advisories"]')!;
    expect(advisories.textContent).toContain('Vulnerabilities');
    expect(advisories.textContent).toContain('5');
    expect(advisories.textContent).toContain('2');
    const advExisting = [...advisories.querySelectorAll<HTMLAnchorElement>('a')].find((a) =>
      a.textContent?.includes('Existing'),
    );
    expect(advExisting?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2?tab=advisories&existingOnly=true',
    );
    const codePanel = element.querySelector('[data-testid="panel-code"]')!;
    const dismissed = [...codePanel.querySelectorAll<HTMLAnchorElement>('a')].find((a) =>
      a.textContent?.includes('Dismissed'),
    );
    expect(dismissed?.textContent).toContain('4');
    expect(dismissed?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2?tab=findings&dismissed=only',
    );

    const counts = element.querySelector('[data-testid="merge-request-counts"]')?.textContent;
    expect(counts).toContain('5 advisories');
    expect(counts).toContain('4 dismissed');
  });

  it('leaves the chart out when the merge request has only one run', async () => {
    const fixture = await render([{ analysis: mr.latestAnalysis, severities: [] }]);
    expect((fixture.nativeElement as HTMLElement).querySelector('app-column-chart')).toBeNull();
  });

  it('charts the line coverage of the runs that uploaded coverage', async () => {
    const fixture = await render([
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
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('Coverage over time');
    expect(element.querySelector('app-line-chart')).not.toBeNull();
    expect(element.querySelector('app-column-chart')).not.toBeNull();
  });

  it('leaves the coverage chart out until two runs uploaded coverage', async () => {
    const fixture = await render([
      { analysis: analysisSummary({ id: 'a1' }), severities: [] },
      { analysis: analysisSummary({ id: 'a2', coverage: coverageTotals() }), severities: [] },
    ]);
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-column-chart')).not.toBeNull();
    expect(element.querySelector('app-line-chart')).toBeNull();
  });

  it('says when the project or the merge request cannot be loaded', async () => {
    const fixture = TestBed.createComponent(MergeRequestPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('mrId', '42');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/projects/p1').flush(project);
    http
      .expectOne('/api/projects/p1/merge-requests/42')
      .flush('', { status: 404, statusText: 'Not Found' });
    for (const request of http.match(() => true)) {
      request.flush('', { status: 500, statusText: 'Error' });
    }
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('Merge request not found');
    expect(element.querySelector('a[href="/projects/p1/merge-requests"]')?.textContent).toContain(
      'All merge requests',
    );

    const other = TestBed.createComponent(MergeRequestPageComponent);
    other.componentRef.setInput('projectId', 'p1');
    other.componentRef.setInput('mrId', '42');
    other.detectChanges();
    TestBed.tick();
    for (const request of http.match(() => true)) {
      request.flush('', { status: 500, statusText: 'Error' });
    }
    await other.whenStable();
    expect((other.nativeElement as HTMLElement).textContent).toContain(
      'Could not load this project.',
    );
  });
});
