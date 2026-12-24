import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import {
  ArchitectureFilter,
  ArchitectureGraphResponse,
  ArchitectureMetricsResponse,
} from '../../models/architecture.model';
import { ArchitectureTabComponent } from './architecture-tab.component';

describe('ArchitectureTabComponent', () => {
  let http: HttpTestingController;

  const defaultFilter: ArchitectureFilter = { sort: 'Coupling', page: 1 };

  const metricsResponse: ArchitectureMetricsResponse = {
    summary: {
      moduleCount: 2,
      typeCount: 2,
      averageInstability: 0.5,
      averageDistance: 0.25,
      maxDistance: 0.5,
      maxCoupling: 3,
      maxLcom4: 2,
      lowCohesionTypes: 1,
    },
    modules: [
      {
        name: 'App.Core',
        language: 'csharp',
        typeCount: 1,
        abstractTypeCount: 1,
        afferentCoupling: 1,
        efferentCoupling: 0,
        instability: 0,
        abstractness: 1,
        distance: 0,
      },
      {
        name: 'app/web',
        language: 'typescript',
        typeCount: 1,
        abstractTypeCount: 0,
        afferentCoupling: 0,
        efferentCoupling: 1,
        instability: 1,
        abstractness: 0,
        distance: 0,
      },
    ],
    types: [
      {
        name: 'Endpoint',
        namespace: 'App.Api',
        filePath: 'src/Api/Endpoint.cs',
        line: 5,
        language: 'csharp',
        kind: 'class',
        methodCount: 2,
        fieldCount: 1,
        afferentCoupling: 0,
        efferentCoupling: 3,
        instability: 1,
        lcom4: 2,
      },
    ],
    totalTypes: 55,
    page: 1,
    pageSize: 50,
    moduleCycles: [],
    typeCycles: [],
    limits: [
      { language: 'csharp', maxCoupling: 25, maxLcom4: 1 },
      { language: 'typescript', maxCoupling: 25, maxLcom4: 1 },
    ],
  };

  const graphResponse: ArchitectureGraphResponse = {
    summary: metricsResponse.summary,
    modules: metricsResponse.modules,
    types: metricsResponse.types,
    moduleEdges: [],
    typeEdges: [],
    moduleCycles: [],
    typeCycles: [],
    limits: metricsResponse.limits,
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
      imports: [ArchitectureTabComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    response: ArchitectureMetricsResponse = metricsResponse,
    withGraph = true,
  ): Promise<ComponentFixture<ArchitectureTabComponent>> {
    const fixture = TestBed.createComponent(ArchitectureTabComponent);
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('filter', defaultFilter);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/analyses/a1/architecture?sort=Coupling&page=1&pageSize=50')
      .flush(response);
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    if (withGraph) {
      http.expectOne('/api/analyses/a1/architecture/graph').flush(graphResponse);
      await new Promise((resolve) => setTimeout(resolve));
      fixture.detectChanges();
    }
    return fixture;
  }

  it('lists the modules furthest from the main sequence until all are asked for', async () => {
    const [template] = metricsResponse.modules;
    const modules = Array.from({ length: 25 }, (_, i) => ({
      ...template,
      name: `App.M${i}`,
      distance: i / 25,
    }));
    // No coupling either way: its distance means nothing.
    const isolated = { ...template, name: 'App.Alone', distance: 1, afferentCoupling: 0 };
    const fixture = await render({ ...metricsResponse, modules: [isolated, ...modules] });
    const element = fixture.nativeElement as HTMLElement;
    const names = () =>
      [...element.querySelectorAll('[aria-label="Modules"] tbody tr')].map((r) =>
        r.querySelector('td')?.textContent?.trim(),
      );
    expect(names()).toHaveLength(20);
    expect(names()[0]).toBe('App.M24');
    expect(element.querySelector('[data-testid="metrics-help"]')?.textContent).toContain('LCOM4');

    const emitted: Partial<ArchitectureFilter>[] = [];
    fixture.componentInstance.filterChange.subscribe((f) => emitted.push(f));
    [...element.querySelectorAll('button')]
      .find((b) => b.textContent?.includes('Show all 26'))!
      .click();
    expect(emitted).toEqual([{ allModules: true }]);
    fixture.componentRef.setInput('filter', { ...defaultFilter, allModules: true });
    fixture.detectChanges();
    expect(names()).toHaveLength(26);
    expect(names().at(-1)).toBe('App.Alone');
  });

  it('renders summary tiles, modules, and types and emits filter changes', async () => {
    const fixture = await render();
    const emitted: Partial<ArchitectureFilter>[] = [];
    fixture.componentInstance.filterChange.subscribe((f) => emitted.push(f));

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('App.Core');
    expect(el.textContent).toContain('Endpoint');
    expect(el.textContent).toContain('Low cohesion types');

    const search = el.querySelector(
      'input[aria-label="Filter modules or types"]',
    ) as HTMLInputElement;
    search.value = 'End';
    search.dispatchEvent(new Event('input'));

    const lang = el.querySelector('select[aria-label="Language"]') as HTMLSelectElement;
    lang.value = 'csharp';
    lang.dispatchEvent(new Event('change'));

    const sort = el.querySelector('select[aria-label="Sort types by"]') as HTMLSelectElement;
    sort.value = 'Cohesion';
    sort.dispatchEvent(new Event('change'));

    const nextBtn = [...el.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Next',
    );
    nextBtn?.click();

    expect(emitted).toEqual([
      { q: 'End', page: 1 },
      { language: 'csharp', page: 1 },
      { sort: 'Cohesion', page: 1 },
      { page: 2 },
    ]);
  });

  it('counts module cycles, marks their members and what is over the limits', async () => {
    const fixture = await render({
      ...metricsResponse,
      moduleCycles: [{ language: 'csharp', members: ['App.Core', 'App.Api'] }],
      limits: [{ language: 'csharp', maxCoupling: 2, maxLcom4: 1 }],
    });
    const emitted: Partial<ArchitectureFilter>[] = [];
    fixture.componentInstance.filterChange.subscribe((f) => emitted.push(f));
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain('Module cycles');
    expect(el.textContent).toContain('cycle 1');
    expect(el.textContent).toContain('Ce up to 2, LCOM4 up to 1');
    // Ce 3 is over 2 and LCOM4 2 is over 1.
    expect(el.querySelectorAll('td span[style*="--color-chart-over"]')).toHaveLength(2);

    const show = [...el.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('2 modules · show'),
    );
    show?.click();
    expect(emitted).toEqual([{ view: 'graph', level: 'modules', cycles: true, node: undefined }]);
  });

  it('does not reload the tables when only the diagrams change', async () => {
    const fixture = await render();
    fixture.componentRef.setInput('filter', {
      ...defaultFilter,
      view: 'treemap',
      node: 'App.Core',
    });
    fixture.detectChanges();
    TestBed.tick();
    expect(http.match('/api/analyses/a1/architecture?sort=Coupling&page=1&pageSize=50')).toEqual(
      [],
    );
  });

  it('shows empty state when analysis has no architecture metrics', async () => {
    const fixture = await render(
      {
        summary: null,
        modules: [],
        types: [],
        totalTypes: 0,
        page: 1,
        pageSize: 50,
        moduleCycles: [],
        typeCycles: [],
        limits: [],
      },
      false,
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'This analysis has no architecture metrics.',
    );
  });

  it('shows error state when loading fails', async () => {
    const fixture = TestBed.createComponent(ArchitectureTabComponent);
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('filter', defaultFilter);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/analyses/a1/architecture?sort=Coupling&page=1&pageSize=50')
      .flush('Server error', { status: 500, statusText: 'Server Error' });
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Could not load architecture metrics.',
    );
  });
});
