import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { ProjectSummary } from '../../models/project.model';
import { ProjectListPageComponent } from './project-list-page.component';

describe('ProjectListPageComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectListPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    response: object | null,
    status = 200,
    inputs: Record<string, unknown> = {},
  ) {
    const fixture = TestBed.createComponent(ProjectListPageComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/projects')
      .flush(response, status === 200 ? undefined : { status, statusText: 'Error' });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  function project(overrides: Partial<ProjectSummary> = {}): ProjectSummary {
    return {
      id: 'p1',
      name: 'alpha',
      repoUrl: 'https://github.com/acme/alpha',
      mainBranch: 'main',
      createdAt: '2026-01-01T00:00:00Z',
      branchCount: 2,
      latestMainAnalysis: analysisSummary({ gate: 'Failed', newIssues: 2, existingIssues: 3 }),
      ...overrides,
    };
  }

  const text = (element: Element | null | undefined) =>
    element?.textContent?.replace(/\s+/g, ' ').trim();
  const parts = (element: Element) => [...element.children].map((child) => text(child)).join(' ');

  it('lists projects with the gate and open issues of main', async () => {
    const element = await render([
      project(),
      project({ id: 'p2', name: 'beta', latestMainAnalysis: null }),
    ]);

    const rows = element.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe('/projects/p1');
    expect(rows[0].textContent).toContain('Failed');
    expect(rows[0].textContent).toContain('0123456');
    expect(rows[0].textContent).toContain('5');
    expect(rows[1].textContent).toContain('Not analyzed');
  });

  it('shows active branch count when provided', async () => {
    const element = await render([project({ branchCount: 8, activeBranchCount: 3 })]);

    const cell = element.querySelector('tbody tr td:last-child')!;
    expect(cell.textContent?.trim()).toBe('3');
    expect(cell.getAttribute('title')).toBe('3 active of 8 total branches');
  });

  it('shows KPI indicator tiles, column chart, severity and kind breakdowns', async () => {
    const element = await render([
      project({
        id: 'p1',
        name: 'alpha',
        branchCount: 5,
        activeBranchCount: 3,
        activeMergeRequestCount: 2,
        latestMainAnalysis: analysisSummary({
          id: 'a1',
          gate: 'Failed',
          newIssues: 1,
          existingIssues: 3,
          fixedIssues: 2,
        }),
        severities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
          { severity: 'Low', count: 1 },
        ],
        kinds: [
          { kind: 'Sast', count: 2 },
          { kind: 'Sca', count: 2 },
        ],
      }),
      project({
        id: 'p2',
        name: 'beta',
        branchCount: 2,
        activeBranchCount: 1,
        latestMainAnalysis: analysisSummary({
          id: 'a2',
          gate: 'Passed',
          newIssues: 0,
          existingIssues: 0,
          fixedIssues: 1,
        }),
        severities: [],
        kinds: [],
      }),
      project({ id: 'p3', name: 'gamma', branchCount: 1, latestMainAnalysis: null }),
    ]);

    const tiles = [...element.querySelectorAll('dl > div')].map((d) => text(d));
    expect(tiles[0]).toContain('1 of 3');
    expect(tiles[0]).toContain('1 failing');
    expect(tiles[0]).toContain('1 not analyzed');
    expect(tiles[1]).toContain('4');
    expect(tiles[1]).toContain('3 critical & high');
    expect(tiles[2]).toContain('50%');
    expect(tiles[2]).toContain('1 of 2 clean');
    expect(tiles[3]).toContain('5 branches');
    expect(tiles[3]).toContain('2 active MRs');

    expect(element.querySelector('app-column-chart svg')?.getAttribute('aria-label')).toContain(
      'Open issues by project and severity: 2 columns',
    );
    expect(
      element.querySelector('app-segmented-bar [role="group"]')?.getAttribute('aria-label'),
    ).toBe('Open issues across projects by severity');

    const kinds = [...element.querySelectorAll('.card ul.flex-col > li')].map((li) => parts(li));
    expect(kinds).toEqual(['Code (SAST) 2', 'Dependencies 2', 'Secrets 0']);
  });

  it('renders gate history strips, sparklines, trend deltas and row indicators', async () => {
    const element = await render([
      project({
        id: 'p1',
        name: 'alpha',
        activeMergeRequestCount: 2,
        latestMainAnalysis: analysisSummary({
          gate: 'Failed',
          newIssues: 2,
          existingIssues: 3,
          fixedIssues: 1,
          dismissedIssues: 4,
        }),
        severities: [
          { severity: 'Critical', count: 1 },
          { severity: 'High', count: 2 },
          { severity: 'Medium', count: 2 },
        ],
        mainTrend: [
          {
            analysisId: 't1',
            createdAt: '2026-11-28T10:00:00Z',
            gate: 'Passed',
            openIssues: 2,
            newIssues: 0,
            fixedIssues: 0,
          },
          {
            analysisId: 't2',
            createdAt: '2026-11-29T10:00:00Z',
            gate: 'Passed',
            openIssues: 3,
            newIssues: 1,
            fixedIssues: 0,
          },
          {
            analysisId: 't3',
            createdAt: '2026-11-30T10:00:00Z',
            gate: 'Failed',
            openIssues: 5,
            newIssues: 2,
            fixedIssues: 1,
          },
        ],
      }),
    ]);

    const row = element.querySelector('table:not(details table) tbody tr')!;
    expect(row.textContent).toContain('+2 new');
    expect(row.textContent).toContain('-1 fixed');
    expect(row.textContent).toContain('1 crit');
    expect(row.textContent).toContain('2 high');
    expect(row.textContent).toContain('4 dismissed');
    expect(row.textContent).toContain('↑ 2');
    expect(
      row
        .querySelector('[aria-label^="Last 3 main analyses for alpha"]')
        ?.getAttribute('aria-label'),
    ).toBe('Last 3 main analyses for alpha: 2 passed, 1 failed');
    expect(row.querySelector('app-sparkline svg')?.getAttribute('aria-label')).toContain(
      'alpha: 5 open issues across last 3 main analyses',
    );
    expect(row.querySelector('a[href="/projects/p1/merge-requests"]')?.textContent?.trim()).toBe(
      '2',
    );
  });

  it('filters and sorts projects from inputs and updates query params on filter clicks', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const items = [
      project({
        id: 'p1',
        name: 'zeta',
        latestMainAnalysis: analysisSummary({ gate: 'Passed', newIssues: 0, existingIssues: 1 }),
        severities: [{ severity: 'Low', count: 1 }],
      }),
      project({
        id: 'p2',
        name: 'alpha',
        latestMainAnalysis: analysisSummary({ gate: 'Failed', newIssues: 2, existingIssues: 3 }),
        severities: [
          { severity: 'Critical', count: 2 },
          { severity: 'Low', count: 3 },
        ],
      }),
      project({ id: 'p3', name: 'beta', latestMainAnalysis: null }),
    ];

    const element = await render(items, 200, { status: 'failed', sort: 'issues' });
    const rows = [...element.querySelectorAll('table:not(details table) tbody tr')];
    expect(rows.map((r) => text(r.querySelector('a')))).toEqual(['alpha']);

    element.querySelector<HTMLButtonElement>('[aria-label="Filter by gate"] button')!.click();
    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { status: null },
      queryParamsHandling: 'merge',
    });
  });

  it('shows a clear-filters action when filters exclude all projects', async () => {
    const element = await render([project()], 200, { q: 'nonexistent' });

    expect(element.textContent).toContain('No projects match the current filters');
    expect(element.textContent).toContain('Clear filters');
  });

  it('shows an empty state when there are no projects', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No projects yet');
  });

  it('shows an error when the API fails', async () => {
    const element = await render(null, 500);

    expect(element.querySelector('[role="alert"]')).toBeTruthy();
  });

  it('offers no project management to other users', async () => {
    await loadSession(http, currentUser({ isAdmin: false }));
    const element = await render([]);

    expect(element.querySelector('a[href="/settings/projects"]')).toBeNull();
    expect(element.textContent).toContain('An admin adds them');
  });

  it('sends admins to the settings to manage projects', async () => {
    await loadSession(http, currentUser());
    const element = await render([]);

    const links = element.querySelectorAll('a[href="/settings/projects"]');
    expect(links.length).toBe(2);
    expect(links[0].textContent).toContain('Manage projects');
    expect(element.textContent).not.toContain('Add project');
  });
});
