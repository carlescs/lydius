import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { PagedResult } from '../../../../models/analysis.model';
import { analysisSummary, currentUser } from '../../../../testing/fixtures';
import { clickDialogButton } from '../../../../testing/dialogs';
import { loadSession } from '../../../../testing/session';
import { OverviewPanelLayout } from '../../../../models/session.model';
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

  /** `overview` with findings of every kind, coverage and a trend of each kind. */
  const allCategories: Overview = {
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
              coverage: {
                coverableLines: 1000,
                coveredLines: 714,
                branches: 0,
                coveredBranches: 0,
                newCoverableLines: 500,
                newCoveredLines: 291,
                newBranches: null,
                newCoveredBranches: null,
                linePercent: 71.4,
                branchPercent: null,
                newLinePercent: 58.2,
                newBranchPercent: null,
              },
            }),
            severities: [{ severity: 'High', count: 1 }],
            codeSmellSeverities: [{ severity: 'Low', count: 5 }],
            hotspotSeverities: [{ severity: 'Medium', count: 2 }],
            advisorySeverities: [{ severity: 'Critical', count: 3 }],
          }
        : p,
    ),
    trend: overview.trend.map((d) => ({
      ...d,
      openCodeSmells: 7,
      openHotspots: 8,
      openAdvisories: 9,
    })),
  };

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
    expectFeed('projects').flush(feedOf(feed));
    await fixture.whenStable();
    return fixture;
  }

  const feedOf = (
    items: VulnerabilityFeedItem[],
    page = 1,
    total = items.length,
  ): PagedResult<VulnerabilityFeedItem> => ({ items, total, page, pageSize: 10 });

  function expectFeed(scope: string, page = 1) {
    const request = http.expectOne((r) => r.url === '/api/vulnerabilities');
    expect(request.request.params.get('scope')).toBe(scope);
    expect(request.request.params.get('page')).toBe(String(page));
    return request;
  }

  const rows = (element: HTMLElement) => [
    ...element.querySelectorAll('[role=table][aria-label=Projects] [role=rowgroup] > [role=row]'),
  ];
  const projectLinks = (element: HTMLElement) =>
    rows(element).map((row) => row.querySelector('a')!.getAttribute('href'));
  const button = (element: HTMLElement, name: string) =>
    [...element.querySelectorAll('button')].find((b) => text(b)?.startsWith(name))!;

  const text = (element: Element | null | undefined) =>
    element?.textContent?.replace(/\s+/g, ' ').trim();
  /** Text of each child, joined by spaces: blocks have no space between them in `textContent`. */
  const parts = (element: Element) =>
    [...element.children]
      .map((child) => text(child))
      .filter(Boolean)
      .join(' ');

  it('sums up the gates and what is open of each kind in tiles', async () => {
    const element = (await render(allCategories)).nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('dl > div')].map((tile) => parts(tile));
    expect(tiles).toEqual([
      'Projects passing the gate 1 of 3 1 failing · 1 not analyzed',
      'Code issues 3 1 critical & high · +1 new',
      'Code smells 5 no critical or high · +5 new',
      'Security hotspots 2 no critical or high · +2 new',
      'Vulnerabilities 3 3 critical & high · +3 new',
    ]);
    expect(
      [...element.querySelectorAll('dl app-segmented-bar [role=img]')].map((bar) =>
        bar.getAttribute('aria-label'),
      ),
    ).toEqual([
      'Projects by quality gate: Passed: 1 (33%), Failed: 1 (33%), Not analyzed: 1 (33%)',
      'Code issues by severity: High: 1 (33%), Low: 2 (67%)',
      'Code smells by severity: Low: 5 (100%)',
      'Security hotspots by severity: Medium: 2 (100%)',
      'Vulnerabilities by severity: Critical: 3 (100%)',
    ]);
    expect(element.querySelector('dl a')?.getAttribute('href')).toBe('/projects?status=failed');
  });

  it('says so in the tiles when nothing is open', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('dl > div')].map((tile) => parts(tile));
    expect(tiles[4]).toBe('Vulnerabilities 0 nothing open');
  });

  it('lists every project with its gate, failing first', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const items = rows(element);
    expect(projectLinks(element)).toEqual([
      '/projects/p-zeta',
      '/projects/p-alpha',
      '/projects/p-idle',
    ]);
    expect(text(items[0])).toContain('Failed');
    // The reason opens the analysis, which leads with the issues that fail its gate.
    expect(text(items[0].querySelector('a[href="/projects/p-zeta/analyses/a2"]'))).toBe(
      '1 new critical issue',
    );
    expect(text(items[1])).toContain('Passed');
    expect(text(items[2])).toContain('No main-branch analysis yet');
  });

  it('shows what is open of each kind and the coverage of a project', async () => {
    const element = (await render(allCategories)).nativeElement as HTMLElement;

    const [zeta, alpha] = rows(element);
    const cell = (row: Element, tab: string) =>
      [...row.querySelectorAll(`[role=cell] a[href*="?tab=${tab}"] span`)]
        .filter((span) => span.children.length === 0)
        .map(text)
        .filter(Boolean)
        .join(' ');
    expect(cell(zeta, 'findings')).toBe('Code issues 1 +1 new');
    expect(cell(zeta, 'code-smells')).toBe('Code smells 5 +5 new');
    expect(cell(zeta, 'hotspots')).toBe('Security hotspots 2 +2 new');
    expect(cell(zeta, 'advisories')).toBe('Vulnerabilities 3 +3 new');
    expect(cell(zeta, 'coverage')).toBe('Coverage 71.4% 58.2% of new code');
    expect(cell(alpha, 'coverage')).toBe('Coverage – not reported');
  });

  it('sorts the projects from the column headers', async () => {
    const fixture = await render(allCategories);
    const element = fixture.nativeElement as HTMLElement;
    const sorted = () =>
      [...element.querySelectorAll('[role=columnheader][aria-sort]')].map((h) => [
        text(h.querySelector('button')),
        h.getAttribute('aria-sort'),
      ]);
    const table = element.querySelector<HTMLElement>('[role=table][aria-label=Projects]')!;
    expect(sorted()).toEqual([]);

    button(table, 'Code issues').click();
    fixture.detectChanges();
    expect(projectLinks(element)[0]).toBe('/projects/p-alpha');
    expect(sorted()).toEqual([['Code issues ↓', 'descending']]);

    // Lowest coverage first; projects without coverage last.
    button(table, 'Coverage').click();
    fixture.detectChanges();
    expect(projectLinks(element)[0]).toBe('/projects/p-zeta');
    expect(sorted()).toEqual([['Coverage ↑', 'ascending']]);
  });

  it('pages the projects, going back to the first page on a new sort', async () => {
    const fixture = await render({
      ...overview,
      projects: Array.from({ length: 9 }, (_, i) => ({
        ...overview.projects[0],
        id: `p-${i}`,
        name: `project ${i}`,
      })),
    });
    const element = fixture.nativeElement as HTMLElement;
    expect(rows(element)).toHaveLength(8);

    element
      .querySelector<HTMLButtonElement>('app-dot-pager button[aria-label="Next page"]')!
      .click();
    fixture.detectChanges();
    expect(rows(element)).toHaveLength(1);

    button(element.querySelector<HTMLElement>('[role=table]')!, 'Code issues').click();
    fixture.detectChanges();
    expect(rows(element)).toHaveLength(8);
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
          filePath: 'package-lock.json',
          packages: [{ name: 'qs', version: '1.0.0' }],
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
    expect(items).toHaveLength(1);
    expect(text(items[0])).toContain('GHSA-new');
    expect(text(items[0])).toContain('Prototype pollution in qs');
    expect(text(items[0])).toContain('High');
    expect(
      items[0].querySelector('a[href="/projects/p-zeta/analyses/a2/findings/7"]')?.textContent,
    ).toContain('zeta');
    expect(text(items[0])).toContain('· qs 1.0.0');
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
    expectFeed('all').flush(feedOf(feed));
    await fixture.whenStable();

    expect(feedButtons(element).map((b) => b.getAttribute('aria-pressed'))).toEqual([
      'true',
      'false',
    ]);
    const items = [...element.querySelectorAll('[aria-label="Vulnerability feed"] > li')];
    expect(items).toHaveLength(2);
    expect(text(items[0])).toContain('GHSA-new');
    expect(text(items[1])).toContain('GHSA-other');
    expect(text(items[1])).toContain('Does not affect your projects.');
  });

  describe('with several pages of advisories', () => {
    const advisories = Array.from({ length: 25 }, (_, i) => ({
      ...feed[1],
      advisoryId: `GHSA-${i + 1}`,
    }));
    const pageOf = (page: number, all = advisories) =>
      feedOf(all.slice((page - 1) * 10, page * 10), page, all.length);
    const ids = (element: HTMLElement) =>
      [...element.querySelectorAll('[aria-label="Vulnerability feed"] > li')].map((li) =>
        text(li.querySelector('.font-medium')),
      );
    const pager = (element: HTMLElement) =>
      element.querySelector<HTMLElement>('[aria-label="Vulnerability feed pages"]');
    const go = (fixture: ComponentFixture<HomePageComponent>, label: string) => {
      pager(fixture.nativeElement)!
        .querySelector<HTMLButtonElement>(`[aria-label="${label}"]`)!
        .click();
      fixture.detectChanges();
      TestBed.tick();
    };

    async function renderPages() {
      const fixture = await render(overview);
      feedButtons(fixture.nativeElement)[0].click();
      fixture.detectChanges();
      TestBed.tick();
      expectFeed('all').flush(pageOf(1));
      await fixture.whenStable();
      return fixture;
    }

    it('pages through them, keeping the page shown while the next one loads', async () => {
      const fixture = await renderPages();
      const element = fixture.nativeElement as HTMLElement;
      expect(ids(element)).toHaveLength(10);

      go(fixture, 'Next page');
      const request = expectFeed('all', 2);
      expect(ids(element)[0]).toBe('GHSA-1');
      request.flush(pageOf(2));
      await fixture.whenStable();
      expect(ids(element)[0]).toBe('GHSA-11');

      go(fixture, 'Page 3 of 3');
      expectFeed('all', 3).flush(pageOf(3));
      await fixture.whenStable();
      expect(ids(element)).toHaveLength(5);
    });

    it('starts at the first page of another scope', async () => {
      const fixture = await renderPages();
      const element = fixture.nativeElement as HTMLElement;
      go(fixture, 'Next page');
      expectFeed('all', 2).flush(pageOf(2));
      await fixture.whenStable();

      feedButtons(element)[1].click();
      fixture.detectChanges();
      TestBed.tick();
      expectFeed('projects', 1).flush(feedOf([feed[0]]));
      await fixture.whenStable();

      expect(ids(element)).toEqual(['GHSA-new']);
      expect(pager(element)).toBeNull();
    });

    it('keeps the pager when a page fails to load', async () => {
      const fixture = await renderPages();
      const element = fixture.nativeElement as HTMLElement;
      go(fixture, 'Next page');
      expectFeed('all', 2).flush(null, { status: 500, statusText: 'Server error' });
      await fixture.whenStable();

      expect(element.textContent).toContain('Could not load the vulnerability feed.');
      go(fixture, 'Previous page');
      expectFeed('all', 1).flush(pageOf(1));
      await fixture.whenStable();
      expect(ids(element)[0]).toBe('GHSA-1');
    });

    it('goes back to the last page when the feed shrank', async () => {
      const fixture = await renderPages();
      go(fixture, 'Page 3 of 3');
      expectFeed('all', 3).flush(pageOf(3, advisories.slice(0, 15)));
      await Promise.resolve();
      TestBed.tick();
      expectFeed('all', 2).flush(pageOf(2, advisories.slice(0, 15)));
      await fixture.whenStable();

      expect(ids(fixture.nativeElement)).toHaveLength(5);
    });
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
    expectFeed('all').flush(feedOf([]));
    await fixture.whenStable();

    expect(element.textContent).toContain('No advisories have been synced yet.');
  });

  it('charts what is open and the scans over time', async () => {
    const fixture = await render(allCategories);
    const element = fixture.nativeElement as HTMLElement;
    const chart = () => element.querySelector('app-line-chart svg')?.getAttribute('aria-label');

    expect(element.querySelectorAll('app-column-chart svg')).toHaveLength(1);
    expect(text(element)).toContain('4 scans in 30 days · 75% passed the gate · 1 failed');
    expect(chart()).toContain('6 open code issues on Fri, Dec 4, 2026');

    const kinds = element.querySelector<HTMLElement>('[aria-label="What to chart"]')!;
    for (const [name, label] of [
      ['Smells', '7 open code smells'],
      ['Hotspots', '8 open security hotspots'],
      ['Vulnerabilities', '9 open vulnerabilities'],
    ]) {
      button(kinds, name).click();
      fixture.detectChanges();
      expect(chart()).toContain(`${label} on Fri, Dec 4, 2026`);
      expect(text(kinds.querySelector('[aria-pressed=true]'))).toBe(name);
    }
  });

  it("hides the projects the user hid, and saves the user's pick", async () => {
    await loadSession(http, currentUser({ overview: { hiddenProjects: ['p-zeta'], layout: [] } }));
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;
    const shown = () => projectLinks(element);

    expect(shown()).toEqual(['/projects/p-alpha', '/projects/p-idle']);
    const picker = element.querySelector<HTMLButtonElement>('app-project-picker button')!;
    expect(picker.getAttribute('aria-label')).toBe('Projects in the table: 2 of 3 shown');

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
    expect(save.request.body).toEqual({
      overview: { hiddenProjects: ['p-zeta', 'p-idle'] },
    });
    save.flush(currentUser({ overview: { hiddenProjects: ['p-zeta', 'p-idle'], layout: [] } }));
    await fixture.whenStable();
    expect(shown()).toEqual(['/projects/p-alpha']);
  });

  it('says so when the pick could not be saved', async () => {
    await loadSession(http, currentUser());
    const fixture = await render();
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('app-project-picker button')!.click();
    fixture.detectChanges();
    document.querySelector<HTMLInputElement>('[role=dialog] input[type=checkbox]')!.click();
    await Promise.resolve();
    http
      .expectOne('/api/auth/preferences')
      .flush(null, { status: 500, statusText: 'Server error' });
    await fixture.whenStable();

    expect(text(element.querySelector('[role=alert]'))).toBe(
      'Could not save which projects to show.',
    );
    expect(rows(element)).toHaveLength(3);
  });

  it('says so when every project is hidden', async () => {
    await loadSession(
      http,
      currentUser({ overview: { hiddenProjects: ['p-alpha', 'p-idle', 'p-zeta'], layout: [] } }),
    );
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.textContent).toContain('Every project is hidden.');
    expect(rows(element)).toHaveLength(0);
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

  describe('with a layout of the user', () => {
    const layout: OverviewPanelLayout[] = [
      { id: 'recent', x: 0, y: 0, w: 6, h: 1, hidden: false },
      { id: 'open-trend', x: 0, y: 1, w: 3, h: 2, hidden: true },
      { id: 'scans', x: 0, y: 1, w: 3, h: 2, hidden: true },
    ];
    const withLayout = (saved: OverviewPanelLayout[]) =>
      currentUser({ overview: { hiddenProjects: [], layout: saved } });
    const panels = (element: HTMLElement) =>
      [...element.querySelectorAll<HTMLElement>('[data-panel]')].map((p) => p.dataset['panel']);

    async function renderFor(saved: OverviewPanelLayout[]) {
      await loadSession(http, withLayout(saved));
      const fixture = await render();
      return { fixture, element: fixture.nativeElement as HTMLElement };
    }

    function click(fixture: ComponentFixture<HomePageComponent>, name: string) {
      button(fixture.nativeElement, name).click();
      fixture.detectChanges();
    }

    /** Lets the save's promises run, then draws the page. */
    async function settle(fixture: ComponentFixture<HomePageComponent>) {
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();
    }

    it('applies it', async () => {
      const { element } = await renderFor(layout);

      expect(panels(element)).toEqual(['recent', 'summary', 'projects', 'feed']);
      // Nothing follows the range.
      expect(element.querySelector('[aria-label="Trend range"]')).toBeNull();
    });

    it('uses the default when none is saved', async () => {
      const { element } = await renderFor([]);

      expect(panels(element)).toEqual([
        'summary',
        'projects',
        'open-trend',
        'scans',
        'recent',
        'feed',
      ]);
    });

    it('saves the changes', async () => {
      const { fixture, element } = await renderFor([]);
      click(fixture, 'Customize');
      element.querySelector<HTMLButtonElement>('[aria-label="Hide Projects"]')!.click();
      fixture.detectChanges();
      click(fixture, 'Save');

      const save = http.expectOne('/api/auth/preferences');
      const sent = save.request.body.overview.layout as OverviewPanelLayout[];
      expect(Object.keys(save.request.body.overview)).toEqual(['layout']);
      expect(sent).toHaveLength(6);
      expect(sent.find((p) => p.id === 'projects')?.hidden).toBe(true);
      save.flush(withLayout(sent));
      await settle(fixture);

      expect(panels(element)).not.toContain('projects');
      expect(button(element, 'Customize')).toBeDefined();
    });

    it('keeps the changes to try again when they could not be saved', async () => {
      const { fixture, element } = await renderFor([]);
      click(fixture, 'Customize');
      element.querySelector<HTMLButtonElement>('[aria-label="Hide Projects"]')!.click();
      click(fixture, 'Save');
      http
        .expectOne('/api/auth/preferences')
        .flush(null, { status: 500, statusText: 'Server error' });
      await settle(fixture);

      expect(text(element.querySelector('[role=alert]'))).toBe(
        'Could not save the layout of the page.',
      );
      expect(panels(element)).not.toContain('projects');

      click(fixture, 'Cancel');
      expect(element.querySelector('[role=alert]')).toBeNull();
      expect(panels(element)).toContain('projects');
    });

    it('goes back to the default once confirmed', async () => {
      const { fixture, element } = await renderFor(layout);
      click(fixture, 'Customize');
      click(fixture, 'Reset to default');
      await clickDialogButton('Reset to default');

      const save = http.expectOne('/api/auth/preferences');
      expect(save.request.body).toEqual({ overview: { layout: [] } });
      save.flush(withLayout([]));
      await settle(fixture);

      expect(panels(element)[0]).toBe('summary');
      expect(panels(element)).toHaveLength(6);
    });
  });
});
