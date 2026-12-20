import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ArchitectureFilter, ArchitectureGraphResponse } from '../../models/architecture.model';
import { ArchitectureDiagramsComponent } from './architecture-diagrams.component';

describe('ArchitectureDiagramsComponent', () => {
  let http: HttpTestingController;

  const graphResponse: ArchitectureGraphResponse = {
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
        name: 'App.Api',
        language: 'csharp',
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
        name: 'IService',
        namespace: 'App.Core',
        filePath: 'src/Core/IService.cs',
        line: 3,
        language: 'csharp',
        kind: 'interface',
        methodCount: 1,
        fieldCount: 0,
        afferentCoupling: 1,
        efferentCoupling: 0,
        instability: 0,
        lcom4: 0,
      },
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
        efferentCoupling: 1,
        instability: 1,
        lcom4: 2,
      },
    ],
    moduleEdges: [{ source: 'App.Api', target: 'App.Core', language: 'csharp', weight: 1 }],
    typeEdges: [
      {
        source: 'App.Api::Endpoint',
        target: 'App.Core::IService',
        language: 'csharp',
        weight: 1,
      },
    ],
    moduleCycles: [],
    typeCycles: [],
    limits: [{ language: 'csharp', maxCoupling: 25, maxLcom4: 1 }],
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
      imports: [ArchitectureDiagramsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(
    filter: ArchitectureFilter = { sort: 'Coupling', page: 1 },
    response: ArchitectureGraphResponse = graphResponse,
  ): Promise<ComponentFixture<ArchitectureDiagramsComponent>> {
    const fixture = TestBed.createComponent(ArchitectureDiagramsComponent);
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.componentRef.setInput('filter', filter);
    fixture.detectChanges();
    TestBed.tick();
    const query = filter.language ? `?language=${filter.language}` : '';
    http.expectOne(`/api/analyses/a1/architecture/graph${query}`).flush(response);
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    return fixture;
  }

  it('renders the dependency graph canvas by default and asks for other diagrams', async () => {
    const fixture = await render();
    const emitted: Partial<ArchitectureFilter>[] = [];
    fixture.componentInstance.filterChange.subscribe((f) => emitted.push(f));
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('canvas[aria-label="Architecture dependency graph"]')).toBeTruthy();

    const buttons = [...el.querySelectorAll('button')];
    buttons.find((b) => b.textContent?.trim() === 'Main sequence')?.click();
    buttons.find((b) => b.textContent?.trim() === 'Treemap')?.click();
    buttons.find((b) => b.textContent?.trim().startsWith('Types'))?.click();
    buttons.find((b) => b.textContent?.trim() === 'Dependency graph')?.click();

    expect(emitted).toEqual([
      { view: 'main-sequence', node: undefined },
      { view: 'treemap', node: undefined },
      { level: 'types', node: undefined },
    ]);
  });

  it('shows the diagram the query string names', async () => {
    const fixture = await render({ sort: 'Coupling', page: 1, view: 'main-sequence' });
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('svg[aria-label="Main sequence diagram"]')).toBeTruthy();

    fixture.componentRef.setInput('filter', { sort: 'Coupling', page: 1, view: 'map' });
    fixture.detectChanges();
    expect(el.querySelector('canvas[aria-label="Hierarchical architecture map"]')).toBeTruthy();

    fixture.componentRef.setInput('filter', { sort: 'Coupling', page: 1, view: 'treemap' });
    fixture.detectChanges();
    expect(el.querySelector('svg[aria-label="Architecture treemap"]')).toBeTruthy();
  });

  it('loads the graph of the language filtered on and offers only the cycles', async () => {
    const fixture = await render(
      { sort: 'Coupling', page: 1, language: 'csharp' },
      {
        ...graphResponse,
        moduleCycles: [{ language: 'csharp', members: ['App.Api', 'App.Core'] }],
      },
    );
    const emitted: Partial<ArchitectureFilter>[] = [];
    fixture.componentInstance.filterChange.subscribe((f) => emitted.push(f));
    const el = fixture.nativeElement as HTMLElement;

    const cycles = [...el.querySelectorAll('label')].find((l) =>
      l.textContent?.includes('Only cycles (1)'),
    );
    const checkbox = cycles?.querySelector('input') as HTMLInputElement;
    checkbox.checked = true;
    checkbox.dispatchEvent(new Event('change'));

    expect(emitted).toEqual([{ cycles: true, node: undefined }]);
  });
});
