import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { ProjectSummary } from '../../../projects/models/project.model';
import { Overview, VulnerabilityFeedItem } from '../../models/overview.model';
import { HomePageComponent } from './home-page.component';

describe('HomePageComponent', () => {
  let http: HttpTestingController;

  const overview: Overview = {
    days: 30,
    projects: [
      {
        id: 'p-alpha',
        name: 'alpha',
        latestMainAnalysis: analysisSummary({ id: 'a1' }),
        severities: [{ severity: 'Low', count: 2 }],
      },
      { id: 'p-idle', name: 'idle', latestMainAnalysis: null, severities: [] },
      {
        id: 'p-zeta',
        name: 'zeta',
        latestMainAnalysis: analysisSummary({
          id: 'a2',
          gate: 'Failed',
          gateReason: '1 new critical issue',
          newIssues: 2,
        }),
        severities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
          { severity: 'Medium', count: 1 },
        ],
      },
    ],
    severities: [
      { severity: 'Critical', count: 1 },
      { severity: 'High', count: 2 },
      { severity: 'Medium', count: 1 },
      { severity: 'Low', count: 2 },
    ],
    kinds: [
      { kind: 'Sca', count: 4 },
      { kind: 'Secret', count: 2 },
    ],
    trend: [
      { date: '2026-12-02', openIssues: 3, passedAnalyses: 1, failedAnalyses: 0 },
      { date: '2026-12-03', openIssues: 4, passedAnalyses: 0, failedAnalyses: 0 },
      { date: '2026-12-04', openIssues: 6, passedAnalyses: 2, failedAnalyses: 1 },
    ],
    recentAnalyses: [
      {
        analysis: analysisSummary({ id: 'a2', gate: 'Failed', newIssues: 3 }),
        projectId: 'p-zeta',
        projectName: 'zeta',
      },
    ],
  };

  const projects: Partial<ProjectSummary>[] = [
    { id: 'p-alpha', branchCount: 4, activeBranchCount: 2, activeMergeRequestCount: 1 },
    { id: 'p-idle', branchCount: 0, activeBranchCount: 0 },
    { id: 'p-zeta', branchCount: 3, activeBranchCount: 3, activeMergeRequestCount: 2 },
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HomePageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    response: Overview = overview,
    days?: string,
    feed: VulnerabilityFeedItem[] = [],
  ): Promise<ComponentFixture<HomePageComponent>> {
    const fixture = TestBed.createComponent(HomePageComponent);
    if (days) fixture.componentRef.setInput('days', days);
    fixture.detectChanges();
    TestBed.tick();
    const request = http.expectOne((r) => r.url === '/api/overview');
    expect(request.request.params.get('days')).toBe(days ?? '30');
    request.flush(response);
    http.expectOne('/api/projects').flush(projects);
    expectFeed('projects').flush(feed);
    await fixture.whenStable();
    return fixture;
  }

  function expectFeed(scope: string) {
    const request = http.expectOne((r) => r.url === '/api/vulnerabilities');
    expect(request.request.params.get('scope')).toBe(scope);
    return request;
  }

  const text = (element: Element | null | undefined) =>
    element?.textContent?.replace(/\s+/g, ' ').trim();
  /** Text of each child, joined by spaces: blocks have no space between them in `textContent`. */
  const parts = (element: Element) =>
    [...element.children]
      .map((child) => text(child))
      .filter(Boolean)
      .join(' ');

  it('sums up the gates, open issues, scans and branches in tiles', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('dl > div')].map((tile) => parts(tile));
    expect(tiles).toEqual([
      'Projects passing the gate 1 of 3 1 failing · 1 not analyzed',
      'Open code issues 6 3 critical & high (50%) +2 new / −0 fixed in the latest scans',
      'Dependency advisories 0 nothing open',
      'Scans, last 30 days 4 75% passed the gate · 1 failed',
      'Active branches 5 of 7 3 active merge requests',
    ]);
    expect(
      element.querySelector('dl app-segmented-bar [role=img]')?.getAttribute('aria-label'),
    ).toBe('Projects by quality gate: Passed: 1 (33%), Failed: 1 (33%), Not analyzed: 1 (33%)');
    expect(element.querySelector('dl a')?.getAttribute('href')).toBe('/projects?status=failed');
  });

  it('summarises the dependency advisories apart from the code issues', async () => {
    const withAdvisories: Overview = {
      ...overview,
      projects: overview.projects.map((p) =>
        p.id === 'p-alpha' ? { ...p, advisorySeverities: [{ severity: 'Critical', count: 2 }] } : p,
      ),
      advisorySeverities: [
        { severity: 'Critical', count: 2 },
        { severity: 'Low', count: 1 },
      ],
    };
    const element = (await render(withAdvisories)).nativeElement as HTMLElement;

    expect(element.textContent).toContain('Issues and advisories by project');
    expect(
      element
        .querySelector('[aria-label="Dependency advisories by severity"]')
        ?.getAttribute('aria-label'),
    ).toBeTruthy();
    const row = [...element.querySelectorAll('app-project-health-panel li[role=row]')].find((r) =>
      r.textContent!.includes('alpha'),
    );
    expect(row?.querySelector('a[href="/projects/p-alpha/dependencies"]')?.textContent).toContain(
      '2 critical',
    );
  });

  it('leaves the advisories summary out when nothing is vulnerable', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.textContent).not.toContain('Advisories by severity');
  });

  it('lists all projects with their gate status and reason, failing first', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const items = [...element.querySelectorAll('[aria-label="Project quality gates"] > li')];
    expect(items.length).toBe(3);
    expect(items[0].querySelector('a')?.getAttribute('href')).toBe('/projects/p-zeta');
    expect(text(items[0])).toContain('Failed');
    expect(text(items[0])).toContain('1 new critical issue');
    expect(text(items[0])).toContain('4 open');
    // The reason opens the analysis, which leads with the issues that fail its gate.
    expect(items[0].querySelector('a[href="/projects/p-zeta/analyses/a2"]')?.textContent).toContain(
      '1 new critical issue',
    );
    expect(items[1].querySelector('a')?.getAttribute('href')).toBe('/projects/p-alpha');
    expect(text(items[1])).toContain('Passed');
    expect(items[2].querySelector('a')?.getAttribute('href')).toBe('/projects/p-idle');
    expect(text(items[2])).toContain('Not analyzed');
  });

  it('shows code issues, code smells, security hotspots and vulnerabilities for projects', async () => {
    const withAllCategories: Overview = {
      ...overview,
      projects: overview.projects.map((p) =>
        p.id === 'p-zeta'
          ? {
              ...p,
              latestMainAnalysis: analysisSummary({
                id: 'a2',
                gate: 'Failed',
                gateReason: '5 new low or higher issues.',
                codeNewIssues: 1,
                codeSmellNewIssues: 5,
                hotspotNewIssues: 2,
                advisoryNewIssues: 3,
              }),
              severities: [{ severity: 'High', count: 1 }],
              codeSmellSeverities: [{ severity: 'Low', count: 5 }],
              hotspotSeverities: [{ severity: 'Medium', count: 2 }],
              advisorySeverities: [{ severity: 'Critical', count: 3 }],
            }
          : p,
      ),
    };
    const element = (await render(withAllCategories)).nativeElement as HTMLElement;

    const item = element.querySelector('[aria-label="Project quality gates"] > li')!;
    const content = text(item)!;
    expect(content).toContain('11 open');
    expect(content).toContain('Code issues +1 new 1');
    expect(content).toContain('Code smells +5 new 5');
    expect(content).toContain('Security hotspots +2 new 2');
    expect(content).toContain('Vulnerabilities +3 new 3');
    expect(
      item.querySelector('a[href="/projects/p-zeta/analyses/a2?tab=code-smells"]'),
    ).toBeTruthy();
    expect(item.querySelector('a[href="/projects/p-zeta/analyses/a2?tab=hotspots"]')).toBeTruthy();
    expect(
      item.querySelector('a[href="/projects/p-zeta/analyses/a2?tab=advisories"]'),
    ).toBeTruthy();
  });

  const feed: VulnerabilityFeedItem[] = [
    {
      advisoryId: 'GHSA-new',
      summary: 'Prototype pollution in qs',
      severity: 'High',
      published: '2026-12-10T08:00:00Z',
      helpUri: 'https://osv.dev/vulnerability/GHSA-new',
      affected: [
        {
          projectId: 'p-zeta',
          projectName: 'zeta',
          analysisId: 'a2',
          findingId: 7,
          message: 'qs 1.0.0 is affected by GHSA-new. Fixed in 1.0.1.',
          isNew: true,
        },
      ],
    },
    {
      advisoryId: 'GHSA-other',
      summary: null,
      severity: 'Low',
      published: null,
      affected: [],
    },
  ];

  const feedButtons = (element: HTMLElement) => [
    ...element.querySelectorAll<HTMLButtonElement>(
      '[aria-label="Vulnerability feed scope"] button',
    ),
  ];

  it('lists the advisories affecting the projects by default', async () => {
    const element = (await render(overview, undefined, [feed[0]])).nativeElement as HTMLElement;

    expect(feedButtons(element).map((b) => [text(b), b.getAttribute('aria-pressed')])).toEqual([
      ['All advisories', 'false'],
      ['Affecting my projects', 'true'],
    ]);
    const items = [...element.querySelectorAll('[aria-label="Vulnerability feed"] > li')];
    expect(items.length).toBe(1);
    expect(text(items[0])).toContain('GHSA-new');
    expect(text(items[0])).toContain('Prototype pollution in qs');
    expect(text(items[0])).toContain('High');
    expect(items[0].querySelector('a[href="/projects/p-zeta"]')?.textContent).toContain('zeta');
    expect(
      items[0].querySelector('a[href="/projects/p-zeta/analyses/a2/findings/7"]')?.textContent,
    ).toContain('qs 1.0.0 is affected by GHSA-new. Fixed in 1.0.1.');
    expect(text(items[0])).toContain('· new');
    const link = items[0].querySelector('a[href="https://osv.dev/vulnerability/GHSA-new"]');
    expect(link?.textContent).toContain('GHSA-new');
    expect(link?.getAttribute('target')).toBe('_blank');
  });

  it('switches the feed to all advisories', async () => {
    const fixture = await render(overview, undefined, [feed[0]]);
    const element = fixture.nativeElement as HTMLElement;

    feedButtons(element)[0].click();
    fixture.detectChanges();
    TestBed.tick();
    expectFeed('all').flush(feed);
    await fixture.whenStable();

    expect(feedButtons(element).map((b) => b.getAttribute('aria-pressed'))).toEqual([
      'true',
      'false',
    ]);
    const items = [...element.querySelectorAll('[aria-label="Vulnerability feed"] > li')];
    expect(items.length).toBe(2);
    expect(text(items[0])).toContain('GHSA-new');
    expect(text(items[1])).toContain('GHSA-other');
    expect(text(items[1])).toContain('Does not affect your projects.');
  });

  it('says so when there is no advisory', async () => {
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('[aria-label="Vulnerability feed"]')).toBeNull();
    expect(element.textContent).toContain(
      'No dependency vulnerabilities are open on your main branches.',
    );

    feedButtons(element)[0].click();
    fixture.detectChanges();
    TestBed.tick();
    expectFeed('all').flush([]);
    await fixture.whenStable();

    expect(element.textContent).toContain('No advisories have been synced yet.');
  });

  it('shows passing projects in the quality gates list when none fail', async () => {
    const element = (
      await render({
        ...overview,
        projects: overview.projects.filter((p) => p.id !== 'p-zeta'),
      })
    ).nativeElement as HTMLElement;

    const items = [...element.querySelectorAll('[aria-label="Project quality gates"] > li')];
    expect(items.length).toBe(2);
    expect(text(items[0])).toContain('Passed');
    expect(text(items[1])).toContain('Not analyzed');
    expect(
      element.querySelector('app-dot-pager [aria-label="Project quality gates"] button'),
    ).toBeNull();
  });

  it('pages the quality gates list at 4 projects per page with a dot pager', async () => {
    const fiveProjects: Overview = {
      ...overview,
      projects: [
        ...overview.projects,
        { ...overview.projects[0], id: 'p-4', name: 'delta' },
        { ...overview.projects[0], id: 'p-5', name: 'epsilon' },
      ],
    };
    const element = (await render(fiveProjects)).nativeElement as HTMLElement;

    expect(element.querySelectorAll('[aria-label="Project quality gates"] > li').length).toBe(4);
    const next = element.querySelector<HTMLButtonElement>(
      'app-dot-pager button[aria-label="Next page"]',
    );
    expect(next).toBeTruthy();
    next!.click();
    TestBed.tick();

    expect(element.querySelectorAll('[aria-label="Project quality gates"] > li').length).toBe(1);
  });

  it('charts open issues by project, severity and kind, and the trends', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.querySelectorAll('app-column-chart svg').length).toBe(1); // scans per day
    expect(element.querySelectorAll('app-project-health-panel li[role=row]').length).toBe(3);
    expect(element.querySelector('app-line-chart svg')?.getAttribute('aria-label')).toContain(
      '6 open issues on Fri, Dec 4, 2026',
    );
    const severities = [
      ...element.querySelectorAll('[aria-label="Open issues by severity"] button'),
    ].map((p) => p.getAttribute('aria-label'));
    expect(severities).toEqual([
      'Critical: 1 (17%)',
      'High: 2 (33%)',
      'Medium: 1 (17%)',
      'Low: 2 (33%)',
    ]);
    const kinds = [...element.querySelectorAll('.card ul.gap-2\\.5 > li')].map((li) => parts(li));
    expect(kinds).toEqual(['Code (SAST) 0', 'Dependencies 4', 'Secrets 2']);
  });

  it('shows projects without open issues too, after the others', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('app-project-health-panel li[role=row]')];
    expect(tiles.map((t) => t.querySelector('a')!.getAttribute('href'))).toEqual([
      '/projects/p-zeta',
      '/projects/p-alpha',
      '/projects/p-idle',
    ]);
  });

  it("hides the projects the user hid, and saves the user's pick", async () => {
    await loadSession(http, currentUser({ overview: { hiddenProjects: ['p-zeta'] } }));
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    const shown = () =>
      [...element.querySelectorAll('app-project-health-panel li[role=row]')].map((t) =>
        t.querySelector('a')!.getAttribute('href'),
      );

    expect(shown()).toEqual(['/projects/p-alpha', '/projects/p-idle']);
    const picker = element.querySelector<HTMLButtonElement>('app-project-picker button')!;
    expect(picker.getAttribute('aria-label')).toBe('Projects in the panel: 2 of 3 shown');

    picker.click();
    fixture.detectChanges();
    const boxes = [
      ...document.querySelectorAll<HTMLInputElement>('[role=dialog] input[type=checkbox]'),
    ];
    expect(boxes.map((b) => [b.nextElementSibling?.textContent?.trim(), b.checked])).toEqual([
      ['alpha', true],
      ['idle', true],
      ['zeta', false],
    ]);
    boxes[1].click(); // hide idle
    fixture.detectChanges();

    expect(shown()).toEqual(['/projects/p-alpha']); // shown at once
    await Promise.resolve();
    const save = http.expectOne('/api/auth/preferences');
    expect(save.request.method).toBe('PUT');
    expect(save.request.body).toEqual({ overview: { hiddenProjects: ['p-zeta', 'p-idle'] } });
    save.flush(currentUser({ overview: { hiddenProjects: ['p-zeta', 'p-idle'] } }));
    await fixture.whenStable();
    expect(shown()).toEqual(['/projects/p-alpha']);
  });

  it('says so when every project is hidden', async () => {
    await loadSession(
      http,
      currentUser({ overview: { hiddenProjects: ['p-alpha', 'p-idle', 'p-zeta'] } }),
    );
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.textContent).toContain('Every project is hidden.');
    expect(element.querySelector('app-project-health-panel')).toBeNull();
  });

  it('opens the projects with issues of a selected severity', async () => {
    const fixture = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('[aria-label="Open issues by severity"] button')!
      .click();

    expect(navigate).toHaveBeenCalledWith(['/projects'], { queryParams: { severity: 'Critical' } });
  });

  it('links the recent analyses', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const item = element.querySelector('[aria-label="Recent analyses"] li')!;
    expect(item.querySelector('a')?.getAttribute('href')).toBe('/projects/p-zeta/analyses/a2');
    expect(text(item)).toContain('3 new');
  });

  it('keeps the range in the query string', async () => {
    const fixture = await render(overview, '90');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const buttons = [
      ...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>(
        '[aria-label="Trend range"] button',
      ),
    ];

    expect(buttons.map((b) => b.getAttribute('aria-pressed'))).toEqual(['false', 'false', 'true']);
    buttons[1].click();
    buttons[0].click();

    expect(navigate).toHaveBeenNthCalledWith(1, [], {
      queryParams: { days: null },
      queryParamsHandling: 'merge',
    });
    expect(navigate).toHaveBeenNthCalledWith(2, [], {
      queryParams: { days: 7 },
      queryParamsHandling: 'merge',
    });
  });

  it('offers admins to add the first project', async () => {
    await loadSession(http, currentUser());
    const element = (await render({ ...overview, projects: [], recentAnalyses: [] }))
      .nativeElement as HTMLElement;

    expect(text(element.querySelector('h2'))).toBe('No projects yet');
    expect(element.querySelector('a.btn')?.getAttribute('href')).toBe('/settings/projects');
    expect(element.querySelector('app-line-chart')).toBeNull();
  });
});
