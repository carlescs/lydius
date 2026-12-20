import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { ArchitectureMapComponent } from './architecture-map.component';

function createMockContext2D(): CanvasRenderingContext2D {
  return {
    save: vi.fn(),
    restore: vi.fn(),
    scale: vi.fn(),
    translate: vi.fn(),
    fillRect: vi.fn(),
    beginPath: vi.fn(),
    closePath: vi.fn(),
    moveTo: vi.fn(),
    lineTo: vi.fn(),
    arcTo: vi.fn(),
    bezierCurveTo: vi.fn(),
    fill: vi.fn(),
    stroke: vi.fn(),
    clip: vi.fn(),
    setLineDash: vi.fn(),
    fillText: vi.fn(),
    measureText: vi.fn((text: string) => ({ width: text.length * 6 })),
    fillStyle: '',
    strokeStyle: '',
    lineWidth: 1,
    globalAlpha: 1,
    font: '',
    textBaseline: 'alphabetic',
  } as unknown as CanvasRenderingContext2D;
}

describe('ArchitectureMapComponent', () => {
  let mockCtx: CanvasRenderingContext2D;

  beforeEach(() => {
    if (typeof globalThis.ResizeObserver === 'undefined') {
      globalThis.ResizeObserver = class {
        observe(): void {}
        unobserve(): void {}
        disconnect(): void {}
      } as unknown as typeof ResizeObserver;
    }

    mockCtx = createMockContext2D();
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(mockCtx);
    vi.spyOn(globalThis, 'requestAnimationFrame').mockImplementation((cb) => {
      cb(0);
      return 1;
    });

    TestBed.configureTestingModule({
      imports: [ArchitectureMapComponent],
      providers: [provideRouter([])],
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  function createFixture(
    overrides: {
      granularity?: 'modules' | 'types';
      showAllEdges?: boolean;
      searchQuery?: string;
      selectedId?: string | null;
      cyclesOnly?: boolean;
    } = {},
  ): ComponentFixture<ArchitectureMapComponent> {
    const fixture = TestBed.createComponent(ArchitectureMapComponent);
    fixture.componentRef.setInput('modules', [
      {
        name: 'App.Api.Users',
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
        name: 'App.Core.Domain',
        language: 'csharp',
        typeCount: 3,
        abstractTypeCount: 1,
        afferentCoupling: 1,
        efferentCoupling: 1,
        instability: 0.5,
        abstractness: 0.33,
        distance: 0.67,
      },
      {
        name: 'App.Core.Util',
        language: 'csharp',
        typeCount: 1,
        abstractTypeCount: 0,
        afferentCoupling: 0,
        efferentCoupling: 0,
        instability: 0,
        abstractness: 0,
        distance: 0,
      },
    ]);
    fixture.componentRef.setInput('types', [
      {
        name: 'UserController',
        namespace: 'App.Api.Users',
        filePath: 'src/Api/UserController.cs',
        line: 10,
        language: 'csharp',
        kind: 'class',
        methodCount: 4,
        fieldCount: 1,
        afferentCoupling: 0,
        efferentCoupling: 28,
        instability: 1,
        lcom4: 2,
      },
      {
        name: 'Entity',
        namespace: 'App.Core.Domain',
        filePath: 'src/Core/Entity.cs',
        line: 5,
        language: 'csharp',
        kind: 'class',
        methodCount: 2,
        fieldCount: 1,
        afferentCoupling: 1,
        efferentCoupling: 0,
        instability: 0,
        lcom4: 1,
      },
    ]);
    fixture.componentRef.setInput('moduleEdges', [
      { source: 'App.Api.Users', target: 'App.Core.Domain', language: 'csharp', weight: 2 },
      { source: 'App.Core.Domain', target: 'App.Api.Users', language: 'csharp', weight: 1 },
    ]);
    fixture.componentRef.setInput('typeEdges', [
      {
        source: 'App.Api.Users::UserController',
        target: 'App.Core.Domain::Entity',
        language: 'csharp',
        weight: 1,
      },
    ]);
    fixture.componentRef.setInput('moduleCycles', [
      { language: 'csharp', members: ['App.Api.Users', 'App.Core.Domain'] },
    ]);
    fixture.componentRef.setInput('limits', [{ language: 'csharp', maxCoupling: 25, maxLcom4: 1 }]);
    fixture.componentRef.setInput('granularity', overrides.granularity ?? 'modules');
    fixture.componentRef.setInput('showAllEdges', overrides.showAllEdges ?? false);
    fixture.componentRef.setInput('searchQuery', overrides.searchQuery ?? '');
    fixture.componentRef.setInput('cyclesOnly', overrides.cyclesOnly ?? false);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    if (overrides.selectedId !== undefined) {
      fixture.componentRef.setInput('selectedId', overrides.selectedId);
    }
    fixture.detectChanges();
    return fixture;
  }

  it('renders the hierarchical architecture map canvas and draws containers and leaves', () => {
    const fixture = createFixture({ showAllEdges: true, searchQuery: 'Users' });
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('canvas[aria-label="Hierarchical architecture map"]')).toBeTruthy();
    expect(el.textContent).toContain('Dependencies flow left → right');
    expect(mockCtx.fillRect).toHaveBeenCalled();
    expect(mockCtx.fillText).toHaveBeenCalled();
  });

  it('renders types granularity with health limits and findings link in inspector', () => {
    const fixture = createFixture({
      granularity: 'types',
      selectedId: 'App.Api.Users::UserController',
    });
    const el = fixture.nativeElement as HTMLElement;
    const inspector = el.querySelector('[aria-label="Selected component"]');
    expect(inspector).toBeTruthy();
    expect(inspector?.textContent).toContain('UserController');
    expect(inspector?.textContent).toContain('Ce 28 is above the maximum of 25');
    expect(inspector?.textContent).toContain('Findings in UserController.cs');
  });

  it('opens the inspector for the selected module, navigates neighbours, and emits actions', () => {
    const fixture = createFixture({ selectedId: 'App.Api.Users' });
    const selectedIds: (string | null)[] = [];
    const searches: string[] = [];
    let fullscreenToggled = false;
    fixture.componentInstance.selectedIdChange.subscribe((id) => selectedIds.push(id));
    fixture.componentInstance.searchFor.subscribe((q) => searches.push(q));
    fixture.componentInstance.toggleFullscreen.subscribe(() => (fullscreenToggled = true));

    const el = fixture.nativeElement as HTMLElement;
    const inspector = el.querySelector('[aria-label="Selected component"]')!;
    expect(inspector.textContent).toContain('Users');
    expect(inspector.textContent).toContain('Depends on (1)');
    expect(inspector.textContent).toContain('Used by (1)');

    // Click neighbour in Depends on list
    const neighbourBtn = [...inspector.querySelectorAll('ul button')].find((b) =>
      b.textContent?.includes('Domain'),
    ) as HTMLButtonElement;
    neighbourBtn.click();
    fixture.detectChanges();
    expect(selectedIds).toContain('App.Core.Domain');

    // Click Zoom to fit & Show in the tables
    const zoomBtn = [...inspector.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Zoom to fit',
    ) as HTMLButtonElement;
    zoomBtn.click();

    const showTablesBtn = [...inspector.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Show in the tables',
    ) as HTMLButtonElement;
    showTablesBtn.click();
    expect(searches).toEqual(['Domain']);

    // Close inspector
    (el.querySelector('button[aria-label="Close inspector"]') as HTMLButtonElement).click();
    expect(selectedIds).toContain(null);

    // Toolbar controls: zoom in, zoom out, fit, fullscreen
    (el.querySelector('button[aria-label="Zoom in"]') as HTMLButtonElement).click();
    (el.querySelector('button[aria-label="Zoom out"]') as HTMLButtonElement).click();
    (el.querySelector('button[aria-label="Fit to screen"]') as HTMLButtonElement).click();
    (el.querySelector('button[aria-label="Fullscreen"]') as HTMLButtonElement).click();
    expect(fullscreenToggled).toBe(true);
  });

  it('handles canvas mouse hover, click, and double-click interactions', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement as HTMLElement;
    const canvas = el.querySelector('canvas')!;

    // Hit-test at a leaf center via layout coordinates
    const layout = (
      fixture.componentInstance as unknown as {
        layout: () => {
          leaves: { rect: { x: number; y: number; width: number; height: number } }[];
        };
      }
    ).layout();
    const firstLeaf = layout.leaves[0];
    expect(firstLeaf).toBeTruthy();

    canvas.dispatchEvent(new MouseEvent('mousemove', { clientX: 50, clientY: 50 }));
    canvas.dispatchEvent(new MouseEvent('mouseleave'));
    canvas.dispatchEvent(new MouseEvent('click', { clientX: 50, clientY: 50 }));
    canvas.dispatchEvent(new MouseEvent('dblclick', { clientX: 50, clientY: 50 }));
    fixture.detectChanges();

    expect(mockCtx.bezierCurveTo).toHaveBeenCalled();
  });
});
