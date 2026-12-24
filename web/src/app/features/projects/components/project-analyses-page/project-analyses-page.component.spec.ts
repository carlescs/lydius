import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { ProjectDetail } from '../../models/project.model';
import { ProjectAnalysesPageComponent } from './project-analyses-page.component';

describe('ProjectAnalysesPageComponent', () => {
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
      imports: [ProjectAnalysesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(inputs: Record<string, string>, project = detail) {
    const fixture = TestBed.createComponent(ProjectAnalysesPageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne((r) => r.url === '/api/projects/p1').flush(project);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    return fixture;
  }

  it('lists the analyses of a branch and why their gate failed', async () => {
    const fixture = await render({ branch: 'feature/x' });
    http
      .expectOne((r) => r.url === '/api/branches/b-pr/analyses')
      .flush({
        items: [
          analysisSummary({ id: 'a3', gate: 'Failed', gateReason: '2 open critical advisories.' }),
          analysisSummary({ id: 'a2' }),
        ],
        total: 2,
        page: 1,
        pageSize: 20,
      });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toBe('Analyses');
    expect(element.querySelector('h2')?.textContent).toContain('Analyses of feature/x');
    expect(element.textContent).toContain('2 analyses');
    expect(element.querySelector('tbody tr')?.textContent).toContain('2 open critical advisories.');
    expect(element.querySelector('tbody a')?.getAttribute('href')).toBe('/projects/p1/analyses/a3');
  });

  it('puts the branch and older branches in the query string', async () => {
    const fixture = await render({});
    http.expectOne((r) => r.url === '/api/branches/b-main/analyses');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const picker = (fixture.nativeElement as HTMLElement).querySelector('select')!;
    picker.value = 'feature/x';
    picker.dispatchEvent(new Event('change'));

    expect(navigate).toHaveBeenCalledWith([], {
      queryParams: { branch: 'feature/x' },
      queryParamsHandling: 'merge',
    });
  });

  it('leads to the first scan while there are no analyses', async () => {
    const fixture = await render({}, { ...detail, branches: [] });
    await fixture.whenStable();
    const link = (fixture.nativeElement as HTMLElement).querySelector('.message a');
    expect(link?.getAttribute('href')).toBe('/projects/p1');
  });
});
