import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ArchitectureMapComponent } from './architecture-map.component';

describe('ArchitectureMapComponent', () => {
  beforeEach(() => {
    if (typeof globalThis.ResizeObserver === 'undefined') {
      globalThis.ResizeObserver = class {
        observe(): void {}
        unobserve(): void {}
        disconnect(): void {}
      } as unknown as typeof ResizeObserver;
    }

    TestBed.configureTestingModule({
      imports: [ArchitectureMapComponent],
      providers: [provideRouter([])],
    });
  });

  function createFixture(): ComponentFixture<ArchitectureMapComponent> {
    const fixture = TestBed.createComponent(ArchitectureMapComponent);
    fixture.componentRef.setInput('modules', [
      {
        name: 'App.Api',
        language: 'csharp',
        typeCount: 2,
        abstractTypeCount: 0,
        afferentCoupling: 0,
        efferentCoupling: 1,
        instability: 1,
        abstractness: 0,
        distance: 0,
      },
      {
        name: 'App.Core',
        language: 'csharp',
        typeCount: 3,
        abstractTypeCount: 1,
        afferentCoupling: 1,
        efferentCoupling: 0,
        instability: 0,
        abstractness: 0.33,
        distance: 0.67,
      },
    ]);
    fixture.componentRef.setInput('types', []);
    fixture.componentRef.setInput('moduleEdges', [
      { source: 'App.Api', target: 'App.Core', language: 'csharp', weight: 2 },
    ]);
    fixture.componentRef.setInput('typeEdges', []);
    fixture.componentRef.setInput('granularity', 'modules');
    fixture.detectChanges();
    return fixture;
  }

  it('renders the hierarchical architecture map canvas', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('canvas[aria-label="Hierarchical architecture map"]')).toBeTruthy();
    expect(el.textContent).toContain('Dependencies flow left → right');
  });

  it('opens the inspector for the selected node and lists its dependencies', () => {
    const fixture = createFixture();
    fixture.componentRef.setInput('selectedId', 'App.Api');
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const inspector = el.querySelector('[aria-label="Selected component"]');
    expect(inspector).toBeTruthy();
    expect(inspector?.textContent).toContain('Api');
    expect(inspector?.textContent).toContain('Depends on (1)');
    expect(inspector?.textContent).toContain('Core');
  });
});
