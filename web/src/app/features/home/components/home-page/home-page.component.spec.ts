import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary, currentUser } from '../../../../testing/fixtures';
import { loadSession } from '../../../../testing/session';
import { Overview } from '../../models/overview.model';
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
        latestMainAnalysis: analysisSummary({ id: 'a2', gate: 'Failed' }),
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
  ): Promise<ComponentFixture<HomePageComponent>> {
    const fixture = TestBed.createComponent(HomePageComponent);
    if (days) fixture.componentRef.setInput('days', days);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/info').flush({ name: 'Lydius', version: '1.2.3' });
    const request = http.expectOne((r) => r.url === '/api/overview');
    expect(request.request.params.get('days')).toBe(days ?? '30');
    request.flush(response);
    await fixture.whenStable();
    return fixture;
  }

  const text = (element: Element | null | undefined) =>
    element?.textContent?.replace(/\s+/g, ' ').trim();
  /** Text of each child, joined by spaces: blocks have no space between them in `textContent`. */
  const parts = (element: Element) => [...element.children].map((child) => text(child)).join(' ');

  it('sums up the gates, open issues and scans in tiles', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const tiles = [...element.querySelectorAll('dl > div')].map((tile) => parts(tile));
    expect(tiles).toEqual([
      'Projects passing the gate 1 of 3 ✕ 1 failing · 1 not analyzed',
      'Open issues 6 on main branches',
      'Critical and high 3 50% of open issues',
      'Scans 4 last 30 days · 1 failed the gate',
    ]);
    expect(text(element.querySelector('[role=status]'))).toBe('Lydius 1.2.3');
  });

  it('lists failing projects first, then passing ones, then those never analyzed', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const rows = [...element.querySelectorAll('table:not(details table) tbody tr')];
    expect(rows.map((r) => text(r.querySelector('td')))).toEqual(['zeta', 'alpha', 'idle']);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe('/projects/p-zeta');
    expect(text(rows[2])).toContain('Not analyzed');
    expect(rows[0].querySelector('app-segmented-bar [role=img]')?.getAttribute('aria-label')).toBe(
      'Open issues of zeta by severity: Critical: 1 (25%), High: 2 (50%), Medium: 1 (25%)',
    );
  });

  it('charts the trend, the severities and the kinds', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    expect(element.querySelector('app-line-chart svg')?.getAttribute('aria-label')).toContain(
      '6 open issues on Fri, Dec 4, 2026',
    );
    expect(element.querySelectorAll('app-column-chart tbody tr').length).toBe(3);
    const severities = [...element.querySelectorAll('.card app-segmented-bar [role=img]')].map(
      (p) => p.getAttribute('aria-label'),
    );
    expect(severities).toEqual([
      'Critical: 1 (17%)',
      'High: 2 (33%)',
      'Medium: 1 (17%)',
      'Low: 2 (33%)',
    ]);
    const kinds = [...element.querySelectorAll('.card ul.flex-col > li')].map((li) => parts(li));
    expect(kinds).toEqual(['Code (SAST) 0', 'Dependencies 4', 'Secrets 2']);
  });

  it('links the recent analyses', async () => {
    const element = (await render()).nativeElement as HTMLElement;

    const item = element.querySelector('ul.divide-y li')!;
    expect(item.querySelector('a')?.getAttribute('href')).toBe('/analyses/a2');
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
