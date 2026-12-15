import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  ArchitectureEdge,
  ArchitectureLimits,
  DependencyCycle,
  ModuleMetrics,
  TypeMetrics,
} from '../../models/architecture.model';
import {
  ArchitectureGraphCanvasComponent,
  ArchitectureGraphGranularity,
} from './architecture-graph-canvas.component';

interface MockCanvasContext {
  fillStyle: string | CanvasGradient | CanvasPattern;
  strokeStyle: string | CanvasGradient | CanvasPattern;
  globalAlpha: number;
  lineWidth: number;
  font: string;
  textAlign: CanvasTextAlign;
  textBaseline: CanvasTextBaseline;
  save: ReturnType<typeof vi.fn>;
  restore: ReturnType<typeof vi.fn>;
  setTransform: ReturnType<typeof vi.fn>;
  fillRect: ReturnType<typeof vi.fn>;
  translate: ReturnType<typeof vi.fn>;
  scale: ReturnType<typeof vi.fn>;
  beginPath: ReturnType<typeof vi.fn>;
  moveTo: ReturnType<typeof vi.fn>;
  lineTo: ReturnType<typeof vi.fn>;
  closePath: ReturnType<typeof vi.fn>;
  stroke: ReturnType<typeof vi.fn>;
  fill: ReturnType<typeof vi.fn>;
  arc: ReturnType<typeof vi.fn>;
  strokeText: ReturnType<typeof vi.fn>;
  fillText: ReturnType<typeof vi.fn>;
  setLineDash: ReturnType<typeof vi.fn>;
}

function createMockContext(): MockCanvasContext {
  return {
    fillStyle: '',
    strokeStyle: '',
    globalAlpha: 1,
    lineWidth: 1,
    font: '',
    textAlign: 'start',
    textBaseline: 'alphabetic',
    save: vi.fn(),
    restore: vi.fn(),
    setTransform: vi.fn(),
    fillRect: vi.fn(),
    translate: vi.fn(),
    scale: vi.fn(),
    beginPath: vi.fn(),
    moveTo: vi.fn(),
    lineTo: vi.fn(),
    closePath: vi.fn(),
    stroke: vi.fn(),
    fill: vi.fn(),
    arc: vi.fn(),
    strokeText: vi.fn(),
    fillText: vi.fn(),
    setLineDash: vi.fn(),
  };
}

function makeModule(overrides: Partial<ModuleMetrics> & { name: string }): ModuleMetrics {
  return {
    language: 'csharp',
    typeCount: 4,
    abstractTypeCount: 1,
    afferentCoupling: 1,
    efferentCoupling: 1,
    instability: 0.5,
    abstractness: 0.25,
    distance: 0.1,
    ...overrides,
  };
}

function makeType(
  overrides: Partial<TypeMetrics> & { name: string; namespace?: string },
): TypeMetrics {
  return {
    namespace: 'App.Core',
    filePath: `src/${overrides.name}.cs`,
    line: 1,
    language: 'csharp',
    kind: 'class',
    methodCount: 3,
    fieldCount: 1,
    afferentCoupling: 1,
    efferentCoupling: 1,
    instability: 0.5,
    lcom4: 1,
    ...overrides,
  };
}

function createMouseEvent(
  type: string,
  offsetX: number,
  offsetY: number,
  extra: MouseEventInit = {},
): MouseEvent {
  const evt = new MouseEvent(type, {
    bubbles: true,
    cancelable: true,
    clientX: offsetX,
    clientY: offsetY,
    ...extra,
  });
  Object.defineProperty(evt, 'view', { value: document.defaultView ?? window });
  Object.defineProperty(evt, 'offsetX', { value: offsetX });
  Object.defineProperty(evt, 'offsetY', { value: offsetY });
  return evt;
}

describe('ArchitectureGraphCanvasComponent', () => {
  let mockCtx: MockCanvasContext;
  let resizeCallbacks: ResizeObserverCallback[] = [];
  let origResizeObserver: typeof ResizeObserver | undefined;
  let origGetContext: typeof HTMLCanvasElement.prototype.getContext;
  let origGetBoundingClientRect: typeof Element.prototype.getBoundingClientRect;

  const sampleModules: ModuleMetrics[] = [
    makeModule({ name: 'App.Core', distance: 0.1, afferentCoupling: 2, efferentCoupling: 0 }),
    makeModule({
      name: 'Company.Product.App.Services',
      distance: 0.45,
      typeCount: 9,
      afferentCoupling: 1,
      efferentCoupling: 1,
    }),
    makeModule({
      name: 'src/features/orders/api',
      distance: 0.75,
      typeCount: 16,
      afferentCoupling: 0,
      efferentCoupling: 2,
    }),
  ];

  const sampleModuleEdges: ArchitectureEdge[] = [
    {
      source: 'src/features/orders/api',
      target: 'Company.Product.App.Services',
      language: 'csharp',
      weight: 1,
    },
    { source: 'Company.Product.App.Services', target: 'App.Core', language: 'csharp', weight: 1 },
    { source: 'Missing.Source', target: 'App.Core', language: 'csharp', weight: 1 },
  ];

  const sampleTypes: TypeMetrics[] = [
    makeType({
      name: 'IService',
      namespace: 'App.Core',
      kind: 'interface',
      lcom4: 0,
      afferentCoupling: 2,
      efferentCoupling: 0,
    }),
    makeType({
      name: 'OrderService',
      namespace: 'App.Services',
      lcom4: 2,
      afferentCoupling: 1,
      efferentCoupling: 15,
    }),
    makeType({
      name: 'GodController',
      namespace: 'App.Api',
      lcom4: 4,
      afferentCoupling: 0,
      efferentCoupling: 30,
    }),
  ];

  const sampleTypeEdges: ArchitectureEdge[] = [
    {
      source: 'App.Api::GodController',
      target: 'App.Services::OrderService',
      language: 'csharp',
      weight: 1,
    },
    {
      source: 'App.Services::OrderService',
      target: 'App.Core::IService',
      language: 'csharp',
      weight: 1,
    },
  ];

  beforeEach(() => {
    vi.useFakeTimers();
    mockCtx = createMockContext();
    resizeCallbacks = [];

    origResizeObserver = globalThis.ResizeObserver;
    globalThis.ResizeObserver = class {
      constructor(cb: ResizeObserverCallback) {
        resizeCallbacks.push(cb);
      }
      observe(): void {}
      unobserve(): void {}
      disconnect(): void {}
    } as unknown as typeof ResizeObserver;

    origGetContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = vi.fn(
      () => mockCtx,
    ) as unknown as typeof HTMLCanvasElement.prototype.getContext;

    origGetBoundingClientRect = Element.prototype.getBoundingClientRect;
    Element.prototype.getBoundingClientRect = vi.fn(() => ({
      x: 0,
      y: 0,
      left: 0,
      top: 0,
      right: 900,
      bottom: 560,
      width: 900,
      height: 560,
      toJSON: () => ({}),
    }));

    TestBed.configureTestingModule({
      imports: [ArchitectureGraphCanvasComponent],
      providers: [provideRouter([])],
    });
  });

  afterEach(() => {
    vi.runOnlyPendingTimers();
    vi.useRealTimers();
    if (origResizeObserver) {
      globalThis.ResizeObserver = origResizeObserver;
    }
    HTMLCanvasElement.prototype.getContext = origGetContext;
    Element.prototype.getBoundingClientRect = origGetBoundingClientRect;
    document.documentElement.removeAttribute('data-theme');
  });

  function createComponent(options?: {
    modules?: readonly ModuleMetrics[];
    types?: readonly TypeMetrics[];
    moduleEdges?: readonly ArchitectureEdge[];
    typeEdges?: readonly ArchitectureEdge[];
    granularity?: ArchitectureGraphGranularity;
    searchQuery?: string;
    filterToMatches?: boolean;
    showAllLabels?: boolean;
    isFullscreen?: boolean;
    moduleCycles?: readonly DependencyCycle[];
    typeCycles?: readonly DependencyCycle[];
    limits?: readonly ArchitectureLimits[];
    cyclesOnly?: boolean;
    selectedId?: string | null;
    projectId?: string;
    analysisId?: string;
  }): ComponentFixture<ArchitectureGraphCanvasComponent> {
    const fixture = TestBed.createComponent(ArchitectureGraphCanvasComponent);
    fixture.componentRef.setInput('modules', options?.modules ?? sampleModules);
    fixture.componentRef.setInput('types', options?.types ?? sampleTypes);
    fixture.componentRef.setInput('moduleEdges', options?.moduleEdges ?? sampleModuleEdges);
    fixture.componentRef.setInput('typeEdges', options?.typeEdges ?? sampleTypeEdges);
    if (options?.granularity !== undefined) {
      fixture.componentRef.setInput('granularity', options.granularity);
    }
    if (options?.searchQuery !== undefined) {
      fixture.componentRef.setInput('searchQuery', options.searchQuery);
    }
    if (options?.filterToMatches !== undefined) {
      fixture.componentRef.setInput('filterToMatches', options.filterToMatches);
    }
    if (options?.showAllLabels !== undefined) {
      fixture.componentRef.setInput('showAllLabels', options.showAllLabels);
    }
    if (options?.isFullscreen !== undefined) {
      fixture.componentRef.setInput('isFullscreen', options.isFullscreen);
    }
    for (const name of [
      'moduleCycles',
      'typeCycles',
      'limits',
      'cyclesOnly',
      'selectedId',
      'projectId',
      'analysisId',
    ] as const) {
      if (options?.[name] !== undefined) fixture.componentRef.setInput(name, options[name]);
    }
    fixture.detectChanges();
    vi.advanceTimersByTime(30);
    return fixture;
  }

  function getNodeScreenCoords(
    fixture: ComponentFixture<ArchitectureGraphCanvasComponent>,
    index = 0,
  ): [number, number] {
    const comp = fixture.componentInstance as unknown as {
      nodes: { x: number; y: number }[];
      transform: { x: number; y: number; k: number };
    };
    const node = comp.nodes[index];
    const t = comp.transform;
    return [node.x * t.k + t.x, node.y * t.k + t.y];
  }

  it('renders module graph, draws nodes/edges/labels, and shortens long module names', () => {
    const fixture = createComponent();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('canvas[aria-label="Architecture dependency graph"]')).toBeTruthy();
    expect(mockCtx.fillRect).toHaveBeenCalled();
    // Three nodes, and a second ring around the one far from the main sequence (D 0.75).
    expect(mockCtx.arc).toHaveBeenCalledTimes(4);

    const drawnLabels = mockCtx.fillText.mock.calls.map((c) => c[0]);
    expect(drawnLabels).toContain('App.Core');
    expect(drawnLabels).toContain('…Product.App.Services');
    expect(drawnLabels).toContain('…features/orders/api');
  });

  function redrawAt(
    fixture: ComponentFixture<ArchitectureGraphCanvasComponent>,
    k: number,
    place?: (nodes: { x: number; y: number }[]) => void,
  ): { label: string; screenPx: number }[] {
    const comp = fixture.componentInstance as unknown as {
      nodes: { x: number; y: number }[];
      transform: { x: number; y: number; k: number };
      draw(): void;
    };
    comp.transform = { x: 0, y: 0, k } as typeof comp.transform;
    place?.(comp.nodes);
    const drawn: { label: string; screenPx: number }[] = [];
    mockCtx.fillText.mockReset();
    mockCtx.fillText.mockImplementation((label: string) => {
      const px = Number(/([\d.]+)px/.exec(mockCtx.font)?.[1]);
      drawn.push({ label, screenPx: px * k });
    });
    comp.draw();
    return drawn;
  }

  it('keeps labels a readable size on screen however far the graph is zoomed in', () => {
    const fixture = createComponent();
    for (const k of [1, 2, 4, 8]) {
      const drawn = redrawAt(fixture, k);
      expect(drawn.length).toBe(3);
      for (const { screenPx } of drawn) {
        expect(screenPx).toBeGreaterThanOrEqual(9);
        expect(screenPx).toBeLessThanOrEqual(13);
      }
    }
  });

  it('skips automatic labels that would overlap, but draws them all when asked to', () => {
    const stack = (nodes: { x: number; y: number }[]) =>
      nodes.forEach((n) => {
        n.x = 0;
        n.y = 0;
      });

    const auto = redrawAt(createComponent(), 1, stack);
    expect(auto.length).toBe(1);

    const all = redrawAt(createComponent({ showAllLabels: true }), 1, stack);
    expect(all.length).toBe(3);
  });

  it('shows empty state and no-edges banner when modules and edges are empty', () => {
    const fixture = createComponent({ modules: [], moduleEdges: [] });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain('No dependency edges recorded for this analysis yet.');
    expect(el.textContent).toContain('No matching modules or types to display.');
  });

  it('handles types granularity and truncates when exceeding 600 types', () => {
    const manyTypes: TypeMetrics[] = Array.from({ length: 605 }, (_, i) =>
      makeType({
        name: `Type${i}`,
        namespace: 'App.Bulk',
        afferentCoupling: i % 10,
        efferentCoupling: i,
        lcom4: i % 4,
      }),
    );
    const fixture = createComponent({
      granularity: 'types',
      types: manyTypes,
      typeEdges: [],
    });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain(
      'Showing top 600 most coupled types (5 lower-coupling types omitted for clarity).',
    );
    expect(el.textContent).toContain('No dependency edges recorded for this analysis yet.');
  });

  it('pre-settles large graphs (> 150 nodes) and handles simulation ticks and end', () => {
    const manyModules: ModuleMetrics[] = Array.from({ length: 160 }, (_, i) =>
      makeModule({ name: `Mod.${i}` }),
    );
    const fixture = createComponent({ modules: manyModules, moduleEdges: [] });

    // Advance timers so simulation ticks (including tickCount % 6 === 0) and ends
    vi.advanceTimersByTime(15000);
    fixture.detectChanges();

    expect(mockCtx.arc).toHaveBeenCalled();
  });

  it('filters graph to matched nodes and their direct neighbors when filterToMatches is true', () => {
    const fixture = createComponent({
      searchQuery: 'App.Core',
      filterToMatches: true,
    });

    mockCtx.fillText.mockClear();
    vi.advanceTimersByTime(30);
    // App.Core and its neighbor Company.Product.App.Services should remain; orders/api is 2 hops away and excluded
    const comp = fixture.componentInstance as unknown as {
      nodes: { id: string }[];
      links: unknown[];
    };
    expect(comp.nodes.map((n) => n.id)).toEqual(['App.Core', 'Company.Product.App.Services']);
    expect(comp.links.length).toBe(1);
  });

  it('highlights search matches without filtering when filterToMatches is false', () => {
    const fixture = createComponent({
      searchQuery: 'Services',
      filterToMatches: false,
      showAllLabels: true,
    });

    expect(mockCtx.fillText).toHaveBeenCalled();
  });

  it('supports zoomIn, zoomOut, fitToScreen, and fullscreen toggle controls', () => {
    const fixture = createComponent({ isFullscreen: false });
    const el = fixture.nativeElement as HTMLElement;
    const toggleSpy = vi.fn();
    fixture.componentInstance.toggleFullscreen.subscribe(toggleSpy);

    const zoomInBtn = el.querySelector('button[aria-label="Zoom in"]') as HTMLButtonElement;
    const zoomOutBtn = el.querySelector('button[aria-label="Zoom out"]') as HTMLButtonElement;
    const fitBtn = el.querySelector('button[aria-label="Fit to screen"]') as HTMLButtonElement;
    const fsBtn = el.querySelector('button[aria-label="Fullscreen"]') as HTMLButtonElement;

    const initialZoom = el.textContent;
    zoomInBtn.click();
    vi.advanceTimersByTime(250);
    fixture.detectChanges();

    zoomOutBtn.click();
    vi.advanceTimersByTime(250);
    fixture.detectChanges();

    fitBtn.click();
    vi.advanceTimersByTime(250);
    fixture.detectChanges();

    fsBtn.click();
    expect(toggleSpy).toHaveBeenCalledTimes(1);

    fixture.componentRef.setInput('isFullscreen', true);
    fixture.detectChanges();
    expect(el.querySelector('button[aria-label="Exit fullscreen"]')).toBeTruthy();
    expect(initialZoom).toBeTruthy();
  });

  it('handles hover, click selection, inspector rendering, and clearSelection', () => {
    const fixture = createComponent({ granularity: 'types' });
    const el = fixture.nativeElement as HTMLElement;
    const canvas = el.querySelector('canvas') as HTMLCanvasElement;

    const [sx, sy] = getNodeScreenCoords(fixture, 0);

    // Hover over node 0 (IService) — leaves GodController as non-neighbor and its edge dimmed
    canvas.dispatchEvent(createMouseEvent('mousemove', sx, sy));
    vi.advanceTimersByTime(30);
    expect(canvas.style.cursor).toBe('pointer');

    // Mouseleave clears hover
    canvas.dispatchEvent(createMouseEvent('mouseleave', 0, 0));
    vi.advanceTimersByTime(30);
    expect(canvas.style.cursor).toBe('grab');

    // Click on node 0 selects it and opens inspector
    canvas.dispatchEvent(createMouseEvent('click', sx, sy));
    vi.advanceTimersByTime(30);
    fixture.detectChanges();

    expect(el.textContent).toContain('IService');
    expect(el.textContent).toContain('Kind / Cohesion');

    // Clicking the same node again toggles selection off
    canvas.dispatchEvent(createMouseEvent('click', sx, sy));
    vi.advanceTimersByTime(30);
    fixture.detectChanges();
    expect(el.querySelector('button[aria-label="Close inspector"]')).toBeNull();

    // Select again and close via inspector button
    canvas.dispatchEvent(createMouseEvent('click', sx, sy));
    vi.advanceTimersByTime(30);
    fixture.detectChanges();
    const closeBtn = el.querySelector('button[aria-label="Close inspector"]') as HTMLButtonElement;
    closeBtn.click();
    vi.advanceTimersByTime(30);
    fixture.detectChanges();
    expect(el.querySelector('button[aria-label="Close inspector"]')).toBeNull();
  });

  it('handles node dragging and suppresses click after drag', () => {
    const fixture = createComponent();
    const canvas = fixture.nativeElement.querySelector('canvas') as HTMLCanvasElement;
    const [sx, sy] = getNodeScreenCoords(fixture, 0);

    // Wheel event passes zoom filter
    canvas.dispatchEvent(
      new WheelEvent('wheel', { deltaY: -100, bubbles: true, cancelable: true }),
    );

    // Mousedown on node triggers d3.drag (and zoom filter returns false)
    canvas.dispatchEvent(createMouseEvent('mousedown', sx, sy, { button: 0 }));
    window.dispatchEvent(createMouseEvent('mousemove', sx + 25, sy + 15));
    vi.advanceTimersByTime(30);
    window.dispatchEvent(createMouseEvent('mouseup', sx + 25, sy + 15));

    // Click immediately after drag should be suppressed by hasDragged
    canvas.dispatchEvent(createMouseEvent('click', sx + 25, sy + 15));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('button[aria-label="Close inspector"]')).toBeNull();

    // Mousedown on empty background passes zoom filter
    canvas.dispatchEvent(createMouseEvent('mousedown', 5, 5, { button: 0 }));
    window.dispatchEvent(createMouseEvent('mouseup', 5, 5));
    vi.advanceTimersByTime(50);
  });

  it('reacts to ResizeObserver and theme MutationObserver, and cleans up pending rAF on destroy', async () => {
    const fixture = createComponent();

    // Trigger ResizeObserver callback
    expect(resizeCallbacks.length).toBeGreaterThan(0);
    resizeCallbacks[0]([], {} as ResizeObserver);
    vi.advanceTimersByTime(30);

    // Trigger MutationObserver via data-theme change
    document.documentElement.setAttribute('data-theme', 'dark');
    await Promise.resolve();
    vi.advanceTimersByTime(30);

    // Schedule a draw and destroy before rAF fires
    fixture.componentRef.setInput('searchQuery', 'App');
    fixture.detectChanges();
    fixture.destroy();
  });

  describe('cycles, limits and the inspector', () => {
    const cycleModules: ModuleMetrics[] = [
      makeModule({ name: 'App.Api' }),
      makeModule({ name: 'App.Core' }),
      makeModule({ name: 'App.Data' }),
    ];
    const cycleEdges: ArchitectureEdge[] = [
      { source: 'App.Api', target: 'App.Core', language: 'csharp', weight: 1 },
      { source: 'App.Core', target: 'App.Api', language: 'csharp', weight: 1 },
      { source: 'App.Data', target: 'App.Core', language: 'csharp', weight: 1 },
    ];
    const cycles: DependencyCycle[] = [{ language: 'csharp', members: ['App.Api', 'App.Core'] }];

    type Internals = {
      nodes: { id: string; cycle?: number; health: string }[];
      links: { inCycle: boolean }[];
    };

    it('marks cycle members and draws the edges that close a cycle dashed', () => {
      const fixture = createComponent({
        modules: cycleModules,
        moduleEdges: cycleEdges,
        moduleCycles: cycles,
      });
      const comp = fixture.componentInstance as unknown as Internals;

      expect(comp.nodes.filter((n) => n.cycle === 1).map((n) => n.id)).toEqual([
        'App.Api',
        'App.Core',
      ]);
      expect(comp.links.filter((l) => l.inCycle).length).toBe(2);
      expect(mockCtx.setLineDash).toHaveBeenCalled();
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('In a dependency cycle');
    });

    it('shows only the cycles when asked', () => {
      const fixture = createComponent({
        modules: cycleModules,
        moduleEdges: cycleEdges,
        moduleCycles: cycles,
        cyclesOnly: true,
      });
      const comp = fixture.componentInstance as unknown as Internals;

      expect(comp.nodes.map((n) => n.id)).toEqual(['App.Api', 'App.Core']);
    });

    it("colours types by the project's limits", () => {
      const fixture = createComponent({
        granularity: 'types',
        limits: [{ language: 'csharp', maxCoupling: 10, maxLcom4: 3 }],
      });
      const comp = fixture.componentInstance as unknown as Internals;
      const health = Object.fromEntries(comp.nodes.map((n) => [n.id, n.health]));

      // Ce 15 is over 10 (LCOM4 2 is within 3); Ce 30 is over; Ce 0 is within.
      expect(health).toEqual({
        'App.Core::IService': 'within',
        'App.Services::OrderService': 'over',
        'App.Api::GodController': 'over',
      });
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('Ce > 10 or LCOM4 > 3');
    });

    it('selects the node the page names and lists what it depends on and what uses it', () => {
      const fixture = createComponent({
        modules: cycleModules,
        moduleEdges: cycleEdges,
        moduleCycles: cycles,
        selectedId: 'App.Core',
      });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      const inspector = el.querySelector('[aria-label="Selected node"]') as HTMLElement;

      expect(inspector.textContent).toContain('Depends on (1)');
      expect(inspector.textContent).toContain('Used by (2)');
      expect(inspector.textContent).toContain('In dependency cycle 1, with 1 other module');

      const selected: (string | null)[] = [];
      fixture.componentInstance.selectedIdChange.subscribe((id) => selected.push(id));
      const searched: string[] = [];
      fixture.componentInstance.searchFor.subscribe((q) => searched.push(q));

      const neighbour = [...inspector.querySelectorAll('button')].find(
        (b) => b.textContent?.trim() === 'App.Data',
      );
      neighbour?.click();
      fixture.detectChanges();
      expect(selected).toEqual(['App.Data']);

      const show = [...el.querySelectorAll('button')].find(
        (b) => b.textContent?.trim() === 'Show in the tables',
      );
      show?.click();
      expect(searched).toEqual(['App.Data']);

      fixture.componentRef.setInput('selectedId', null);
      fixture.detectChanges();
      vi.advanceTimersByTime(30);
      fixture.detectChanges();
      expect(el.querySelector('[aria-label="Selected node"]')).toBeNull();
    });

    it('links a type to the findings in its file', () => {
      const fixture = createComponent({
        granularity: 'types',
        selectedId: 'App.Services::OrderService',
        projectId: 'p1',
        analysisId: 'a1',
      });
      fixture.detectChanges();
      const link = (fixture.nativeElement as HTMLElement).querySelector(
        '[aria-label="Selected node"] a',
      ) as HTMLAnchorElement;

      expect(link.textContent).toContain('Findings in OrderService.cs');
      expect(link.getAttribute('href')).toBe(
        '/projects/p1/analyses/a1?tab=findings&q=src%2FOrderService.cs',
      );
    });
  });
});
