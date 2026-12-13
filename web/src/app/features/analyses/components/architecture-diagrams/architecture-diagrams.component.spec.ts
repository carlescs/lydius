import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ArchitectureGraphResponse } from '../../models/architecture.model';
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
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(): Promise<ComponentFixture<ArchitectureDiagramsComponent>> {
    const fixture = TestBed.createComponent(ArchitectureDiagramsComponent);
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/analyses/a1/architecture/graph').flush(graphResponse);
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();
    return fixture;
  }

  it('renders the dependency graph canvas by default and switches between D3 diagrams', async () => {
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('canvas[aria-label="Architecture dependency graph"]')).toBeTruthy();

    const buttons = [...el.querySelectorAll('button')];
    const msBtn = buttons.find((b) => b.textContent?.trim() === 'Main sequence');
    msBtn?.click();
    fixture.detectChanges();
    expect(el.querySelector('svg[aria-label="Main sequence diagram"]')).toBeTruthy();

    const tmBtn = buttons.find((b) => b.textContent?.trim() === 'Treemap');
    tmBtn?.click();
    fixture.detectChanges();
    expect(el.querySelector('svg[aria-label="Architecture treemap"]')).toBeTruthy();
  });
});
