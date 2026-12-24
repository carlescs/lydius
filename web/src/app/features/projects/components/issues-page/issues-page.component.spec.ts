import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { FindingsPage } from '../../../analyses/models/finding.model';
import { ProjectDetail } from '../../models/project.model';
import { IssuesPageComponent } from './issues-page.component';

describe('IssuesPageComponent', () => {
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
        latestAnalysis: analysisSummary({ id: 'a3', branchId: 'b-pr', branchName: 'feature/x' }),
      },
    ],
    ruleStates: {},
    ruleSettings: {},
  };

  const page: FindingsPage = {
    items: [
      {
        id: 7,
        fingerprint: 'fp',
        ruleId: 'csharp/sql-injection',
        kind: 'Sast',
        severity: 'High',
        filePath: 'src/Db.cs',
        line: 12,
        message: 'SQL built from strings.',
        helpUri: null,
        isNew: true,
      },
    ],
    total: 1,
    page: 1,
    pageSize: 25,
    facets: {
      severities: [{ severity: 'High', count: 1 }],
      rules: [{ ruleId: 'csharp/sql-injection', count: 1 }],
      newCount: 1,
      total: 1,
      dismissedCount: 0,
    },
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [IssuesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    inputs: Record<string, unknown> = {},
  ): Promise<ComponentFixture<IssuesPageComponent>> {
    const fixture = TestBed.createComponent(IssuesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne((r) => r.url === '/api/projects/p1').flush(detail);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    return fixture;
  }

  it("lists the open issues of the main branch's latest analysis by default", async () => {
    const fixture = await render();

    const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.get('dismissed')).toBe('false');
    expect(request.request.params.get('scope')).toBe('Branch');
    request.flush(page);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h2')?.textContent).toContain('Open issues of main');
    expect(element.textContent).toContain('SQL built from strings.');
    expect(element.querySelector('a[href="/projects/p1/analyses/a2"]')).toBeTruthy();
  });

  it('shows the selected branch, filtered by the query string', async () => {
    const fixture = await render({ branch: 'feature/x', severity: 'High', newOnly: 'true' });

    const request = http.expectOne((r) => r.url === '/api/analyses/a3/findings');
    expect(request.request.params.get('severity')).toBe('High');
    expect(request.request.params.get('newOnly')).toBe('true');
    request.flush(page);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('h2')?.textContent).toContain(
      'feature/x',
    );
  });

  it('lists every dismissed issue of the branch, linked to the analysis it was last seen in', async () => {
    const fixture = await render({ dismissed: 'only' });

    const request = http.expectOne((r) => r.url === '/api/analyses/a2/findings');
    expect(request.request.params.get('dismissed')).toBe('true');
    expect(request.request.params.get('scope')).toBe('Branch');
    const dismissal = { reason: 'WontFix', comment: null, by: 'ada', at: '2026-12-01T10:00:00Z' };
    request.flush({
      ...page,
      items: [
        { ...page.items[0], isNew: false, dismissal },
        { ...page.items[0], id: 9, fingerprint: 'fp2', isNew: false, dismissal, analysisId: 'a1' },
      ],
      total: 2,
      facets: { ...page.facets, total: 3, dismissedCount: 2 },
    });
    await fixture.whenStable();

    const links = [
      ...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLAnchorElement>('tbody a'),
    ].map((a) => a.getAttribute('href'));
    expect(links).toEqual([
      expect.stringMatching(
        /^\/projects\/p1\/analyses\/a2\/findings\/7\?from=issues&.*tab=findings/,
      ),
      expect.stringMatching(
        /^\/projects\/p1\/analyses\/a1\/findings\/9\?from=issues&.*tab=findings/,
      ),
    ]);
  });

  it('filters by severity from the bar, keeping the branch', async () => {
    const fixture = await render({ branch: 'feature/x' });
    http.expectOne((r) => r.url === '/api/analyses/a3/findings').flush(page);
    await fixture.whenStable();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('button[aria-label^="High: 1"]')
      ?.click();

    expect(navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({
        queryParams: expect.objectContaining({ severity: 'High', page: null }),
        queryParamsHandling: 'merge',
      }),
    );
  });

  it('says so when the project has no analyses', async () => {
    const fixture = TestBed.createComponent(IssuesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne((r) => r.url === '/api/projects/p1').flush({ ...detail, branches: [] });
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No analyses yet');
  });

  it('says when the project cannot be loaded and loads it again on request', async () => {
    const fixture = TestBed.createComponent(IssuesPageComponent);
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
