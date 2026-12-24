import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, coverageTotals } from '../../../../testing/fixtures';
import { AnalysisDetail } from '../../models/analysis-detail.model';
import { FindingItem, FindingsPage } from '../../models/finding.model';
import { AnalysisPageComponent } from './analysis-page.component';

describe('AnalysisPageComponent', () => {
  let http: HttpTestingController;

  const detail: AnalysisDetail = {
    analysis: analysisSummary({
      id: 'a2',
      branchName: 'feature/x',
      gate: 'Failed',
      gateReason: '1 new critical or high issue(s).',
      newIssues: 1,
      baselineAnalysisId: 'a1',
    }),
    projectId: 'p1',
    projectName: 'alpha',
    baselineBranch: 'main',
    baselineCommitSha: 'aaaaaaaaaaaa',
  };

  function finding(overrides: Partial<FindingItem>): FindingItem {
    return {
      id: 1,
      fingerprint: 'f',
      ruleId: 'GHSA-1',
      kind: 'Sca',
      severity: 'High',
      filePath: 'package-lock.json',
      line: null,
      message: 'lodash 4.17.20 is vulnerable',
      helpUri: 'https://osv.dev/vulnerability/GHSA-1',
      isNew: false,
      ...overrides,
    };
  }

  const page: FindingsPage = {
    items: [
      finding({ id: 1, severity: 'Critical', isNew: true, message: 'minimist is vulnerable' }),
      finding({ id: 2, ruleId: 'GHSA-2', severity: 'Low', helpUri: null, line: 12 }),
    ],
    total: 2,
    page: 1,
    pageSize: 50,
    facets: {
      severities: [
        { severity: 'Critical', count: 1 },
        { severity: 'Low', count: 1 },
      ],
      rules: [
        { ruleId: 'GHSA-1', count: 1 },
        { ruleId: 'GHSA-2', count: 1 },
      ],
      newCount: 1,
      total: 2,
      dismissedCount: 0,
    },
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AnalysisPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Lets the page see the analysis: without a tab in the query, it decides the tab before the findings load. */
  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  async function render(
    query: Record<string, string> = {},
    findings: FindingsPage = page,
  ): Promise<ComponentFixture<AnalysisPageComponent>> {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    for (const [name, value] of Object.entries(query)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    http.expectOne((r) => r.url === '/api/analyses/a2/findings').flush(findings);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the gate, the baseline and the findings', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toContain('0123456');
    expect(element.textContent).toContain('1 new critical or high issue(s).');
    expect(element.textContent).toContain('compared with');
    expect(element.querySelector('h1 + p a')?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a1',
    );
    expect(element.querySelector('[data-testid="analysis-counts"]')?.textContent).not.toContain(
      'dismissed',
    );
    const rows = element.querySelectorAll('app-findings-table tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0].textContent).toContain('New');
    expect(rows[0].textContent).toContain('Critical');
    expect(rows[1].textContent).toContain('package-lock.json:12');
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2/findings/1',
    );
  });

  it('counts dismissed issues per category in the panels', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: {
        ...detail.analysis,
        newIssues: 0,
        dismissedIssues: 2,
        breakdown: {
          code: { fixed: 0, dismissed: 2 },
          codeSmells: { fixed: 0, dismissed: 0 },
          hotspots: { fixed: 0, dismissed: 0 },
          advisories: { fixed: 0, dismissed: 0 },
        },
      },
    });
    await settle();
    http.expectOne((r) => r.url === '/api/analyses/a2/findings').flush(page);
    await fixture.whenStable();

    const codePanel = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="panel-code"]',
    )!;
    const dismissedLink = [...codePanel.querySelectorAll('a')].find((t) =>
      t.textContent?.includes('Dismissed'),
    );
    expect(dismissedLink?.textContent).toContain('2');
    expect(dismissedLink?.getAttribute('href')).toBe('/?dismissed=only');
  });

  it('names and links the merge request a scan was for', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: {
        ...detail.analysis,
        mergeRequestId: '12',
        targetBranch: 'develop',
        mergeRequestTitle: 'Add feature X',
        mergeRequestUrl: 'https://github.com/acme/alpha/pull/12',
      },
      baselineBranch: 'develop',
    });
    await settle();
    http.expectOne((r) => r.url === '/api/analyses/a2/findings').flush(page);
    await fixture.whenStable();

    const header = (fixture.nativeElement as HTMLElement).querySelector('h1 + p')!;
    const subtitle = header.textContent?.replace(/\s+/g, ' ').trim();
    expect(subtitle).toContain('merge request 12 into develop');
    expect(subtitle).toContain('Add feature X');
    expect(header.querySelector('a[href="/projects/p1/merge-requests/12"]')).toBeTruthy();
    const external = header.querySelector<HTMLAnchorElement>(
      'a[href="https://github.com/acme/alpha/pull/12"]',
    );
    expect(external?.getAttribute('target')).toBe('_blank');
  });

  it('hides dismissed findings by default and sends the filter from the query string', async () => {
    const defaultFixture = TestBed.createComponent(AnalysisPageComponent);
    defaultFixture.componentRef.setInput('projectId', 'p1');
    defaultFixture.componentRef.setInput('analysisId', 'a2');
    defaultFixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const defaultParams = http.expectOne((r) => r.url === '/api/analyses/a2/findings').request
      .params;
    expect(defaultParams.get('dismissed')).toBe('false');
    // Only the dismissals made from this analysis: no branch scope.
    expect(defaultParams.has('scope')).toBe(false);

    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('severity', 'High');
    fixture.componentRef.setInput('ruleId', 'GHSA-1');
    fixture.componentRef.setInput('newOnly', 'true');
    fixture.componentRef.setInput('dismissed', 'show');
    fixture.componentRef.setInput('page', '3');
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const params = http.expectOne((r) => r.url === '/api/analyses/a2/findings').request.params;

    expect(params.get('severity')).toBe('High');
    expect(params.get('ruleId')).toBe('GHSA-1');
    expect(params.get('newOnly')).toBe('true');
    expect(params.has('dismissed')).toBe(false);
    expect(params.get('page')).toBe('1');
  });

  it('lists code issues and dependency advisories apart', async () => {
    const codeFixture = TestBed.createComponent(AnalysisPageComponent);
    codeFixture.componentRef.setInput('projectId', 'p1');
    codeFixture.componentRef.setInput('analysisId', 'a2');
    codeFixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const codeRequest = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(codeRequest.request.params.getAll('kind')).toEqual(['Sast', 'Secret']);
    codeRequest.flush(page);

    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('tab', 'advisories');
    fixture.detectChanges();
    TestBed.tick();
    http.match('/api/analyses/a2').forEach((r) =>
      r.flush({
        ...detail,
        analysis: { ...detail.analysis, advisoryNewIssues: 1, advisoryExistingIssues: 2 },
      }),
    );
    const request = http
      .match((r) => r.url === '/api/analyses/a2/findings')
      .find((r) => r.request.params.getAll('kind')?.includes('Sca'))!;
    expect(request.request.params.getAll('kind')).toEqual(['Sca']);
    request.flush(page);

    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const tabs = [...element.querySelectorAll<HTMLAnchorElement>('nav a.tab')];
    expect(tabs[3].textContent?.replace(/\s+/g, ' ').trim()).toBe('Advisories 3');
    expect(tabs[3].getAttribute('aria-current')).toBe('page');
  });

  it('sends the dismissed filter and marks dismissed findings', async () => {
    const dismissed: FindingsPage = {
      ...page,
      items: [
        finding({
          dismissal: {
            reason: 'WontFix',
            comment: 'Accepted.',
            by: 'ana',
            at: '2026-12-04T10:00:00Z',
          },
        }),
      ],
      total: 1,
      facets: { ...page.facets, dismissedCount: 1 },
    };
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('dismissed', 'only');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(request.request.params.get('dismissed')).toBe('true');
    request.flush(dismissed);
    await fixture.whenStable();
    fixture.detectChanges();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-findings-table')?.textContent).toContain('Won’t fix');
    const select = [
      ...element.querySelectorAll<HTMLSelectElement>('app-findings-filters select'),
    ].find((s) => s.closest('label')?.textContent?.includes('Dismissed'))!;
    expect(select.value).toBe('only');
    select.value = 'show';
    select.dispatchEvent(new Event('change'));
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: {
        tab: null,
        severity: null,
        ruleId: null,
        newOnly: null,
        existingOnly: null,
        q: null,
        order: null,
        groupBy: null,
        dismissed: 'show',
        page: null,
      },
    });
    select.value = '';
    select.dispatchEvent(new Event('change'));
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: {
        tab: null,
        severity: null,
        ruleId: null,
        newOnly: null,
        existingOnly: null,
        q: null,
        order: null,
        groupBy: null,
        dismissed: null,
        page: null,
      },
    });
  });

  it('hides the dismissed filter while nothing is dismissed', async () => {
    const fixture = await render();

    expect(
      (fixture.nativeElement as HTMLElement).querySelector('app-findings-filters')?.textContent,
    ).not.toContain('Dismissed');
  });

  it('says when all findings are dismissed and lets the user show them', async () => {
    const element = (
      await render(
        {},
        {
          items: [],
          total: 0,
          page: 1,
          pageSize: 50,
          facets: { severities: [], rules: [], newCount: 0, total: 2, dismissedCount: 2 },
        },
      )
    ).nativeElement as HTMLElement;

    expect(element.querySelector('app-segmented-bar')).toBeNull();
    expect(element.textContent).toContain('All issues are dismissed.');
    const select = [
      ...element.querySelectorAll<HTMLSelectElement>('app-findings-filters select'),
    ].find((s) => s.closest('label')?.textContent?.includes('Dismissed'))!;
    expect(select.value).toBe('');
    expect(select.textContent).toContain('Show (2)');
  });

  it('ignores unknown severities in the query string', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('severity', 'Bogus');
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const params = http.expectOne((r) => r.url === '/api/analyses/a2/findings').request.params;

    expect(params.has('severity')).toBe(false);
  });

  it('puts filter changes in the query string and resets the page', async () => {
    const fixture = await render({ page: '2' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element = fixture.nativeElement as HTMLElement;

    const severity = element.querySelector<HTMLSelectElement>('app-findings-filters select')!;
    severity.value = 'Critical';
    severity.dispatchEvent(new Event('change'));
    element.querySelector<HTMLInputElement>('input[type="checkbox"]')!.click();

    expect(navigate).toHaveBeenNthCalledWith(1, [], {
      queryParams: {
        tab: null,
        severity: 'Critical',
        ruleId: null,
        newOnly: null,
        existingOnly: null,
        q: null,
        order: null,
        groupBy: null,
        dismissed: null,
        page: null,
      },
    });
    expect(navigate).toHaveBeenNthCalledWith(2, [], {
      queryParams: {
        tab: null,
        severity: null,
        ruleId: null,
        newOnly: true,
        existingOnly: null,
        q: null,
        order: null,
        groupBy: null,
        dismissed: null,
        page: null,
      },
    });
  });

  it('splits the findings by severity, filtering by the one selected', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const element = fixture.nativeElement as HTMLElement;

    const parts = [...element.querySelectorAll<HTMLButtonElement>('app-segmented-bar button')];
    expect(parts.map((b) => b.getAttribute('aria-label'))).toEqual([
      'Critical: 1 (50%)',
      'Low: 1 (50%)',
    ]);
    parts[1].click();

    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: {
        tab: null,
        severity: 'Low',
        ruleId: null,
        newOnly: null,
        existingOnly: null,
        q: null,
        order: null,
        groupBy: null,
        dismissed: null,
        page: null,
      },
    });
  });

  it('shows the fixed issues in their own tab, linked to their fixes', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('tab', 'fixed');
    fixture.componentRef.setInput('page', '2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: { ...detail.analysis, fixedIssues: 1 },
    });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/fixed');
    expect(request.request.params.get('page')).toBe('1');
    request.flush({
      items: [finding({ id: 7, severity: 'High', message: 'gone' })],
      total: 1,
      page: 1,
      pageSize: 50,
    });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll<HTMLAnchorElement>('nav a.tab')];
    expect(tabs.map((t) => t.textContent?.replace(/\s+/g, ' ').trim())).toEqual([
      'Code issues 4',
      'Code smells 0',
      'Security hotspots 0',
      'Advisories 0',
      'Fixed 1',
    ]);
    expect(tabs[0].getAttribute('href')).toBe('/');
    expect(tabs[4].getAttribute('aria-current')).toBe('page');
    const rows = element.querySelectorAll('app-findings-table tbody tr');
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).not.toContain('New');
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2/fixed/7',
    );
    expect(element.querySelector('app-findings-filters')).toBeNull();
  });

  it('asks for no fixed issues on a first analysis', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('tab', 'fixed');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: { ...detail.analysis, baselineAnalysisId: null },
    });
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'nothing it could have fixed',
    );
  });

  it('says so when no finding matches the filter', async () => {
    const element = (await render({ ruleId: 'nope' }, { ...page, items: [], total: 0 }))
      .nativeElement as HTMLElement;

    expect(element.textContent).toContain('No issues match these filters.');
  });

  it('shows coverage in the stats and in its own tab', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('tab', 'coverage');
    fixture.componentRef.setInput('file', 'calc');
    fixture.componentRef.setInput('sort', 'Bogus');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: { ...detail.analysis, coverage: coverageTotals() },
    });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/coverage');
    expect(request.request.params.get('path')).toBe('calc');
    expect(request.request.params.get('sort')).toBe('Uncovered');
    request.flush({
      coverage: coverageTotals(),
      newCodeKnown: true,
      items: [],
      total: 0,
      page: 1,
      pageSize: 50,
    });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    // Coverage is in its tab, not repeated in the stats.
    expect(element.querySelector('[data-testid="analysis-stats"]')?.textContent).not.toContain(
      'Coverage',
    );
    const stats = element.querySelector('app-coverage-tab dl')!.textContent!.replace(/\s+/g, ' ');
    expect(stats).toContain('Lines80%');
    expect(stats).toContain('New code60%');
    const tabs = [...element.querySelectorAll<HTMLAnchorElement>('nav a.tab')];
    expect(tabs.map((t) => t.textContent?.replace(/\s+/g, ' ').trim())).toEqual([
      'Code issues 4',
      'Code smells 0',
      'Security hotspots 0',
      'Advisories 0',
      'Fixed 0',
      'Coverage 80%',
    ]);
    expect(tabs[5].getAttribute('aria-current')).toBe('page');
    expect(element.querySelector('app-coverage-tab')).not.toBeNull();

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const sort = element.querySelector<HTMLSelectElement>('app-coverage-tab select')!;
    sort.value = 'Coverage';
    sort.dispatchEvent(new Event('change'));
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { tab: 'coverage', file: 'calc', newOnly: null, sort: 'Coverage', page: null },
    });
  });

  it('hides the coverage tab when the analysis has no coverage', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll('nav a.tab')].map((t) => t.textContent);
    expect(tabs.some((t) => t?.includes('Coverage'))).toBe(false);
    expect(element.querySelector('dl')).toBeNull();
  });
  it('opens on the advisories when the analysis has advisories but no code issues', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush({
      ...detail,
      analysis: {
        ...detail.analysis,
        codeNewIssues: 0,
        codeExistingIssues: 0,
        advisoryNewIssues: 1,
        advisoryExistingIssues: 3,
      },
    });
    await settle();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(request.request.params.getAll('kind')).toEqual(['Sca']);
    request.flush(page);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    const tabs = [...element.querySelectorAll<HTMLAnchorElement>('nav a.tab')];
    expect(tabs[3].getAttribute('aria-current')).toBe('page');
    // The default tab has no query string, so the code issues' tab names itself.
    expect(tabs.map((t) => t.getAttribute('href'))).toEqual([
      '/?tab=findings',
      '/?tab=code-smells',
      '/?tab=hotspots',
      '/',
      '/?tab=fixed',
    ]);
  });

  it('links each count to the list behind it, and each finding to its page with the filter', async () => {
    const element = (await render({ severity: 'Critical' })).nativeElement as HTMLElement;

    const panels = [...element.querySelectorAll('[data-testid="issue-type-panels"] section')];
    expect(panels).toHaveLength(4);
    const codeLinks = [...panels[0].querySelectorAll('a')].map((t) => t.getAttribute('href'));
    expect(codeLinks).toEqual([
      '/',
      '/',
      '/?newOnly=true',
      '/?existingOnly=true',
      '/?tab=fixed&category=code',
      '/?dismissed=only',
    ]);
    const finding = element.querySelector('app-findings-table tbody a');
    expect(finding?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2/findings/1?severity=Critical',
    );
  });

  it('shows the groups the server made, without a pager, and asks for the grouping in the URL', async () => {
    const grouped: FindingsPage = {
      ...page,
      items: [],
      total: 300,
      groupedBy: 'ruleGroup',
      groups: [
        { key: 'Injection', label: 'Injection', count: 200, worst: 'Critical', newCount: 2 },
        { key: 'Other', label: 'Other', count: 100, worst: 'Low', newCount: 0 },
      ],
    };
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('groupBy', 'file');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(request.request.params.get('groupBy')).toBe('file');
    request.flush(grouped);
    await settle();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
    http.match((r) => r.params.has('group')).forEach((r) => r.flush({ ...page, items: [] }));
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    const headers = element.querySelectorAll('app-findings-table button[aria-expanded]');
    expect(headers).toHaveLength(2);
    expect(headers[0].textContent).toContain('200');
    expect(element.querySelector('app-pager')).toBeNull();
  });

  it('says when the issues cannot be loaded, and loads them again on request', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    const findings = (r: { url: string }) => r.url === '/api/analyses/a2/findings';
    http.expectOne(findings).flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Could not load the issues.');

    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Try again'))!
      .click();
    TestBed.tick();
    http.expectOne(findings).flush(page);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).not.toContain('Could not load the issues.');
    expect(element.querySelectorAll('app-findings-table tbody tr')).toHaveLength(2);
  });

  it('loads more findings via infinite scroll and links each', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();
    http
      .expectOne((r) => r.url === '/api/analyses/a2/findings')
      .flush({
        ...page,
        items: [finding({ id: 1, message: 'First' })],
        total: 2,
        page: 1,
        pageSize: 1,
      });
    await settle();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();
    TestBed.tick();
    const element = fixture.nativeElement as HTMLElement;

    const page2 = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(page2.request.params.get('page')).toBe('2');
    page2.flush({
      ...page,
      items: [finding({ id: 2, message: 'Second' })],
      total: 2,
      page: 2,
      pageSize: 1,
    });
    await settle();
    await new Promise((r) => setTimeout(r, 30));
    fixture.detectChanges();

    const links = [
      ...element.querySelectorAll('app-findings-table tbody a[href^="/projects/"]'),
    ].map((a) => a.getAttribute('href'));
    expect(links).toEqual([
      '/projects/p1/analyses/a2/findings/1',
      '/projects/p1/analyses/a2/findings/2',
    ]);
  });
  it('narrows the fixed issues to the category its panel counts', async () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('tab', 'fixed');
    fixture.componentRef.setInput('category', 'code-smells');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a2').flush(detail);
    await settle();

    const request = http.expectOne((r) => r.url === '/api/analyses/a2/fixed');
    expect(request.request.params.getAll('kind')).toEqual(['Sast', 'Secret']);
    expect(request.request.params.get('codeSmell')).toBe('true');
    request.flush({ items: [], total: 0, page: 1, pageSize: 50 });
    await fixture.whenStable();

    const note = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="fixed-category"]',
    )!;
    expect(note.textContent).toContain('Only fixed code smells.');
    expect(note.querySelector('a')?.getAttribute('href')).toBe('/?tab=fixed');
  });

  describe('when the gate failed', () => {
    const failed: AnalysisDetail = {
      ...detail,
      analysis: {
        ...detail.analysis,
        gateReason: '14 new critical or high issues.',
        gateFailures: [
          {
            scope: 'New',
            severities: ['Critical', 'High'],
            category: 'All',
            count: 14,
            maxIssues: 0,
          },
        ],
      },
    };

    async function renderFailed(query: Record<string, string> = {}) {
      const fixture = TestBed.createComponent(AnalysisPageComponent);
      fixture.componentRef.setInput('projectId', 'p1');
      fixture.componentRef.setInput('analysisId', 'a2');
      for (const [name, value] of Object.entries(query)) {
        fixture.componentRef.setInput(name, value);
      }
      fixture.detectChanges();
      TestBed.tick();
      http.expectOne('/api/analyses/a2').flush(failed);
      await settle();
      const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
      request.flush(page);
      await fixture.whenStable();
      return { fixture, request, element: fixture.nativeElement as HTMLElement };
    }

    it('opens on the blocking issues, linked from the verdict', async () => {
      const { fixture, request, element } = await renderFailed();
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      expect(request.request.params.get('blocking')).toBe('true');
      // The condition counts every category, so no category narrows the list.
      expect(request.request.params.has('kind')).toBe(false);
      expect(request.request.params.has('hotspot')).toBe(false);
      const verdict = element.querySelector('[data-testid="gate-verdict"]')!;
      expect(verdict.textContent).toContain('Gate failed');
      const link = verdict.querySelector('[data-testid="blocking-link"]')!;
      expect(link.textContent).toContain('Show the 14 blocking issues');
      expect(link.getAttribute('href')).toBe('/?tab=blocking');

      // They have a tab of their own; the others count and list every issue of their kind.
      const links = [...element.querySelectorAll('nav[aria-label="Analysis"] a')];
      expect(links[0].textContent).toMatch(/Blocking\s*14/);
      expect(links[0].getAttribute('aria-current')).toBe('page');
      expect(links[1].getAttribute('href')).toBe('/?tab=findings');

      // A filter keeps the tab, as it would no longer be the default.
      const severity = element.querySelector<HTMLSelectElement>('app-findings-filters select')!;
      severity.value = 'Critical';
      severity.dispatchEvent(new Event('change'));
      fixture.detectChanges();
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: expect.objectContaining({ tab: 'blocking', severity: 'Critical' }),
      });
    });

    it('reads older links to the blocking issues', async () => {
      const { request, element } = await renderFailed({ blocking: 'true', tab: 'findings' });
      expect(request.request.params.get('blocking')).toBe('true');
      expect(
        element.querySelector('nav[aria-label="Analysis"] [aria-current="page"]')?.textContent,
      ).toContain('Blocking');
    });

    it('lists everything when another filter is set, or blocking is off', async () => {
      const { request } = await renderFailed({ newOnly: 'true' });
      expect(request.request.params.has('blocking')).toBe(false);
    });

    it('lists everything when the blocking issues are turned off', async () => {
      const { request, element } = await renderFailed({ blocking: 'false' });
      expect(request.request.params.has('blocking')).toBe(false);
      expect(
        element.querySelector('nav[aria-label="Analysis"] [aria-current="page"]')?.textContent,
      ).toContain('Code issues');
    });
  });

  it('marks the severity selected in the bar, and selecting it again shows every severity', async () => {
    const fixture = await render({ severity: 'Low' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const parts = [
      ...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
        'app-segmented-bar button',
      ),
    ];

    expect(parts.map((p) => p.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
    parts[1].click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: expect.objectContaining({ severity: null }),
    });
  });

  it("keeps the architecture diagrams' state in the query string", () => {
    const fixture = TestBed.createComponent(AnalysisPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('view', 'treemap');
    fixture.componentRef.setInput('cycles', 'true');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const page = fixture.componentInstance as unknown as {
      architectureFilter(): Record<string, unknown>;
      applyArchitectureFilter(change: Record<string, unknown>): void;
    };

    expect(page.architectureFilter()).toEqual(
      expect.objectContaining({ view: 'treemap', cycles: true, level: undefined }),
    );

    page.applyArchitectureFilter({ node: 'App.Core' });
    page.applyArchitectureFilter({ view: 'graph', level: 'types', node: undefined });

    const [first, second] = navigate.mock.calls.map(([, extras]) => extras);
    expect(first?.queryParams).toEqual(
      expect.objectContaining({
        tab: 'architecture',
        view: 'treemap',
        node: 'App.Core',
        cycles: true,
      }),
    );
    expect(first?.replaceUrl).toBe(true);
    expect(second?.queryParams).toEqual(
      expect.objectContaining({ view: null, level: 'types', node: null, cycles: true }),
    );
    expect(second?.replaceUrl).toBe(false);
    http.match(() => true);
  });
});
