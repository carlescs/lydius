import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { ProjectDetail } from '../../models/project.model';
import { ArchitecturePageComponent } from './architecture-page.component';

describe('ArchitecturePageComponent', () => {
  let http: HttpTestingController;

  const detail: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    disabledRules: [],
    ruleSettings: {},
    branches: [
      {
        id: 'b-main',
        name: 'main',
        isMain: true,
        analysisCount: 1,
        latestAnalysis: analysisSummary({ id: 'a-main' }),
      },
    ],
  };

  beforeEach(() => {
    if (typeof globalThis.ResizeObserver === 'undefined') {
      globalThis.ResizeObserver = class {
        observe(): void {}
        unobserve(): void {}
        disconnect(): void {}
      } as unknown as typeof ResizeObserver;
    }

    TestBed.configureTestingModule({
      imports: [ArchitecturePageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads the project latest branch analysis architecture tab', async () => {
    const fixture = TestBed.createComponent(ArchitecturePageComponent);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/projects/p1').flush(detail);
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    http.expectOne('/api/analyses/a-main/architecture?sort=Coupling&page=1&pageSize=50').flush({
      summary: null,
      modules: [],
      types: [],
      totalTypes: 0,
      page: 1,
      pageSize: 50,
    });
    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('This analysis has no architecture metrics.');
  });
});
