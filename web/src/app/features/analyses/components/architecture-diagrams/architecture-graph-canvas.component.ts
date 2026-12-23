import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import {
  drag,
  forceCenter,
  forceCollide,
  forceLink,
  forceManyBody,
  forceSimulation,
  forceX,
  forceY,
  quadtree,
  Quadtree,
  select,
  Simulation,
  SimulationLinkDatum,
  SimulationNodeDatum,
  zoom,
  ZoomBehavior,
  zoomIdentity,
  ZoomTransform,
} from 'd3';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import {
  ArchitectureHealth,
  cycleMembership,
  DISTANCE_FAR,
  DISTANCE_NEAR,
  isCycleEdge,
  isIsolated,
  languageLabel,
  limitsFor,
  moduleHealth,
  nearCoupling,
  shortModuleName,
  typeHealth,
  typeKey,
} from '../../models/architecture-health';
import {
  ArchitectureEdge,
  ArchitectureLevel,
  ArchitectureLimits,
  DependencyCycle,
  ModuleMetrics,
  TypeMetrics,
} from '../../models/architecture.model';

export type ArchitectureGraphGranularity = ArchitectureLevel;

export interface ArchGraphNode extends SimulationNodeDatum {
  /** Module name or type key (`Namespace::Name`). */
  readonly id: string;
  readonly label: string;
  /** What "show in the tables" searches for: the module or type name. */
  readonly name: string;
  readonly sublabel: string;
  readonly language: string;
  readonly radius: number;
  readonly health: ArchitectureHealth;
  /** Why it is near or over its limits, in words; none when within. */
  readonly healthReason?: string;
  /** The dependency cycle it is in (numbered from 1), if any. */
  readonly cycle?: number;
  /** A module with no coupling either way. */
  readonly isolated: boolean;
  readonly ca: number;
  readonly ce: number;
  readonly instability: number;
  readonly filePath?: string;
  readonly line?: number;
  readonly extraLabel?: string;
  readonly extraValue?: string;
  x: number;
  y: number;
}

interface ArchGraphLink extends SimulationLinkDatum<ArchGraphNode> {
  readonly sourceId: string;
  readonly targetId: string;
  readonly weight: number;
  /** Both ends are in the same dependency cycle. */
  readonly inCycle: boolean;
}

/** What the inspector lists of the selected node. */
interface NodeNeighbour {
  readonly id: string;
  readonly label: string;
  readonly inCycle: boolean;
}

interface Palette {
  surface: string;
  surfaceMuted: string;
  fg: string;
  fgMuted: string;
  line: string;
  primary: string;
  within: string;
  near: string;
  over: string;
}

const DEFAULT_WIDTH = 900;
const DEFAULT_HEIGHT = 560;
const MAX_ZOOM_SCALE = 8;
const MIN_ZOOM_SCALE = 0.08;
/** Largest label size on screen, whatever the zoom. */
const LABEL_MAX_SCREEN_PX = 13;
const MAX_TYPE_NODES = 600;
const MAX_NEIGHBOURS = 8;
/** The inspector's width and margin, which the selected node is kept clear of. */
const INSPECTOR_WIDTH = 340;

function readPalette(el: HTMLElement): Palette {
  const s = getComputedStyle(el);
  const v = (name: string, fallback: string) => s.getPropertyValue(name).trim() || fallback;
  return {
    surface: v('--color-surface', '#ffffff'),
    surfaceMuted: v('--color-surface-muted', '#f5f6f9'),
    fg: v('--color-fg', '#1b1e28'),
    fgMuted: v('--color-fg-muted', '#5d6475'),
    line: v('--color-line', '#e2e5ec'),
    primary: v('--color-primary', '#3d5afe'),
    within: v('--color-chart-within', '#257de0'),
    near: v('--color-chart-near', '#f2a600'),
    over: v('--color-chart-over', '#dc3c3d'),
  };
}

function typeHealthReason(t: TypeMetrics, limits: ArchitectureLimits): string | undefined {
  const reasons: string[] = [];
  if (t.efferentCoupling > limits.maxCoupling) {
    reasons.push(`Ce ${t.efferentCoupling} is above the maximum of ${limits.maxCoupling}`);
  } else if (t.efferentCoupling >= nearCoupling(limits.maxCoupling)) {
    reasons.push(`Ce ${t.efferentCoupling} is close to the maximum of ${limits.maxCoupling}`);
  }
  if (t.lcom4 > limits.maxLcom4) {
    reasons.push(`LCOM4 ${t.lcom4} is above the maximum of ${limits.maxLcom4}`);
  }
  return reasons.length > 0 ? reasons.join('; ') : undefined;
}

function moduleHealthReason(m: ModuleMetrics): string | undefined {
  if (isIsolated(m)) return 'No coupling either way, so instability and distance say nothing';
  if (m.distance >= DISTANCE_FAR) return `D ${m.distance.toFixed(2)}: far from the main sequence`;
  if (m.distance >= DISTANCE_NEAR)
    return `D ${m.distance.toFixed(2)}: drifting from the main sequence`;
  return undefined;
}

/** What the graph is built from. */
interface GraphSource {
  readonly granularity: ArchitectureGraphGranularity;
  readonly modules: readonly ModuleMetrics[];
  readonly types: readonly TypeMetrics[];
  readonly moduleEdges: readonly ArchitectureEdge[];
  readonly typeEdges: readonly ArchitectureEdge[];
  readonly cycles: readonly DependencyCycle[];
  readonly limits: readonly ArchitectureLimits[];
  readonly cyclesOnly: boolean;
  /** Only the nodes that match this lower-case text and their neighbours; all when empty. */
  readonly matching: string;
}

type CycleOf = (language: string, id: string) => number | undefined;

const matchesQuery = (n: ArchGraphNode, query: string): boolean =>
  n.label.toLowerCase().includes(query) || n.id.toLowerCase().includes(query);

/** The node of the `i`-th of `count` modules, on a circle until the simulation moves it. */
function moduleNode(
  m: ModuleMetrics,
  i: number,
  count: number,
  cycle: number | undefined,
): ArchGraphNode {
  const angle = (i / Math.max(1, count)) * Math.PI * 2;
  const spread = Math.min(350, 40 + count * 4);
  const radius = Math.max(7, Math.min(24, 6 + Math.sqrt(m.typeCount) * 2.5));
  return {
    id: m.name,
    // Three parts, so siblings in different parents stay apart.
    label: shortModuleName(m.name, 3),
    name: m.name,
    sublabel: `${languageLabel(m.language)} · ${m.typeCount} types`,
    language: m.language,
    radius,
    health: moduleHealth(m),
    healthReason: moduleHealthReason(m),
    cycle,
    isolated: isIsolated(m),
    ca: m.afferentCoupling,
    ce: m.efferentCoupling,
    instability: m.instability,
    extraLabel: 'Abstractness / Distance',
    extraValue: `A=${m.abstractness.toFixed(2)} · D=${m.distance.toFixed(2)}`,
    x: Math.cos(angle) * spread,
    y: Math.sin(angle) * spread,
  };
}

/** The node of the `i`-th of `count` types, on a circle until the simulation moves it. */
function typeNode(
  t: TypeMetrics,
  i: number,
  count: number,
  typeLimits: ArchitectureLimits,
  cycle: number | undefined,
): ArchGraphNode {
  const angle = (i / Math.max(1, count)) * Math.PI * 2;
  const spread = Math.min(500, 60 + count * 2);
  const radius = Math.max(
    5,
    Math.min(18, 5 + Math.sqrt(t.efferentCoupling + t.afferentCoupling) * 1.4),
  );
  const id = typeKey(t);
  return {
    id,
    label: t.name,
    name: t.name,
    sublabel: t.namespace,
    language: t.language,
    radius,
    health: typeHealth(t, typeLimits),
    healthReason: typeHealthReason(t, typeLimits),
    cycle,
    isolated: false,
    filePath: t.filePath,
    line: t.line,
    ca: t.afferentCoupling,
    ce: t.efferentCoupling,
    instability: t.instability,
    extraLabel: 'Kind / Cohesion',
    extraValue: `${t.kind} · LCOM4=${t.lcom4}`,
    x: Math.cos(angle) * spread,
    y: Math.sin(angle) * spread,
  };
}

/** The nodes for the modules or types; of the types, the most coupled ones when there are too many. */
function buildNodes(
  source: GraphSource,
  cycleOf: CycleOf,
): { readonly nodes: ArchGraphNode[]; readonly truncatedCount: number } {
  if (source.granularity === 'modules') {
    const shown = source.cyclesOnly
      ? source.modules.filter((m) => cycleOf(m.language, m.name))
      : source.modules;
    return {
      nodes: shown.map((m, i) => moduleNode(m, i, shown.length, cycleOf(m.language, m.name))),
      truncatedCount: 0,
    };
  }

  const shown = source.cyclesOnly
    ? source.types.filter((t) => cycleOf(t.language, typeKey(t)))
    : source.types;
  const coupling = (t: TypeMetrics) => t.efferentCoupling + t.afferentCoupling;
  const kept =
    shown.length > MAX_TYPE_NODES
      ? [...shown].sort((a, b) => coupling(b) - coupling(a)).slice(0, MAX_TYPE_NODES)
      : shown;
  return {
    nodes: kept.map((t, i) =>
      typeNode(
        t,
        i,
        kept.length,
        limitsFor(source.limits, t.language),
        cycleOf(t.language, typeKey(t)),
      ),
    ),
    truncatedCount: shown.length - kept.length,
  };
}

/** The nodes that match `query` and their neighbours, with the edges between them; everything when it is empty. */
function keepMatches(
  nodes: ArchGraphNode[],
  edges: readonly ArchitectureEdge[],
  query: string,
): { readonly nodes: ArchGraphNode[]; readonly edges: readonly ArchitectureEdge[] } {
  if (!query) return { nodes, edges };
  const matched = new Set(nodes.filter((n) => matchesQuery(n, query)).map((n) => n.id));
  const kept = new Set(matched);
  for (const e of edges) {
    if (matched.has(e.source) || matched.has(e.target)) {
      kept.add(e.source);
      kept.add(e.target);
    }
  }
  return {
    nodes: nodes.filter((n) => kept.has(n.id)),
    edges: edges.filter((e) => kept.has(e.source) && kept.has(e.target)),
  };
}

/** Where and how the graph is drawn: the zoom `k` keeps lines and text at a readable size. */
interface DrawTarget {
  readonly ctx: CanvasRenderingContext2D;
  readonly palette: Palette;
  readonly k: number;
}

interface EdgeStyle {
  readonly color: string;
  readonly alpha: number;
  readonly lineWidth: number;
  readonly withArrows?: boolean;
  readonly dashed?: boolean;
}

interface NodeEmphasis {
  readonly isActive: boolean;
  readonly isNeighbor: boolean;
  readonly isMatch: boolean;
  readonly alpha: number;
}

interface NodeLabel {
  readonly node: ArchGraphNode;
  readonly emphasized: boolean;
  readonly required: boolean;
}

function drawEdgeBatch(
  { ctx, k }: DrawTarget,
  links: readonly ArchGraphLink[],
  style: EdgeStyle,
): void {
  const batch = links.filter(
    (l) => (l.source as ArchGraphNode).x != null && (l.target as ArchGraphNode).x != null,
  );
  if (batch.length === 0) return;
  ctx.save();
  ctx.strokeStyle = style.color;
  ctx.fillStyle = style.color;
  ctx.globalAlpha = style.alpha;
  ctx.lineWidth = style.lineWidth / Math.max(0.4, Math.sqrt(k));
  if (style.dashed) ctx.setLineDash?.([6 / Math.max(0.5, k), 4 / Math.max(0.5, k)]);
  ctx.beginPath();
  for (const l of batch) {
    const s = l.source as ArchGraphNode;
    const t = l.target as ArchGraphNode;
    ctx.moveTo(s.x, s.y);
    ctx.lineTo(t.x, t.y);
  }
  ctx.stroke();
  if (style.dashed) ctx.setLineDash?.([]);

  if (style.withArrows) {
    const arrowLen = 7 / Math.max(0.5, Math.sqrt(k));
    ctx.beginPath();
    for (const l of batch) {
      traceArrow(ctx, l.source as ArchGraphNode, l.target as ArchGraphNode, arrowLen);
    }
    ctx.fill();
  }
  ctx.restore();
}

/** Adds the arrowhead at the target's rim to the path; none when the nodes touch. */
function traceArrow(
  ctx: CanvasRenderingContext2D,
  s: ArchGraphNode,
  t: ArchGraphNode,
  arrowLen: number,
): void {
  const dx = t.x - s.x;
  const dy = t.y - s.y;
  const dist = Math.hypot(dx, dy);
  if (dist < t.radius + 4) return;
  const ux = dx / dist;
  const uy = dy / dist;
  const tipX = t.x - ux * (t.radius + 2);
  const tipY = t.y - uy * (t.radius + 2);
  ctx.moveTo(tipX, tipY);
  ctx.lineTo(
    tipX - ux * arrowLen - uy * (arrowLen * 0.45),
    tipY - uy * arrowLen + ux * (arrowLen * 0.45),
  );
  ctx.lineTo(
    tipX - ux * arrowLen + uy * (arrowLen * 0.45),
    tipY - uy * arrowLen - ux * (arrowLen * 0.45),
  );
  ctx.closePath();
}

/** A node's outline: what is active or matches stands out; isolated modules, which are hollow, have a muted one. */
function outlineOf(
  n: ArchGraphNode,
  { isActive, isMatch }: NodeEmphasis,
  p: Palette,
): { readonly width: number; readonly color: string } {
  if (isActive || isMatch) return { width: 2.5, color: p.primary };
  return n.isolated ? { width: 1.5, color: p.fgMuted } : { width: 1.25, color: p.surface };
}

function drawNode(
  { ctx, palette: p, k }: DrawTarget,
  n: ArchGraphNode,
  emphasis: NodeEmphasis,
): void {
  const ringWidth = 1 / Math.max(0.5, Math.sqrt(k));
  const outline = outlineOf(n, emphasis, p);

  ctx.save();
  ctx.globalAlpha = emphasis.alpha;
  ctx.beginPath();
  ctx.arc(n.x, n.y, n.radius, 0, Math.PI * 2);
  // Isolated modules are hollow: their metrics say nothing.
  ctx.fillStyle = n.isolated ? p.surface : p[n.health];
  ctx.fill();

  ctx.lineWidth = outline.width * ringWidth;
  ctx.strokeStyle = outline.color;
  ctx.stroke();

  // Over a limit: a second, solid ring in the text colour, so it does not rest on colour alone.
  if (n.health === 'over') {
    ctx.beginPath();
    ctx.arc(n.x, n.y, n.radius + 3 * ringWidth, 0, Math.PI * 2);
    ctx.lineWidth = 1.5 * ringWidth;
    ctx.strokeStyle = p.fg;
    ctx.stroke();
  }

  // In a dependency cycle: a dashed ring outside it.
  if (n.cycle !== undefined) {
    ctx.beginPath();
    ctx.arc(n.x, n.y, n.radius + 6 * ringWidth, 0, Math.PI * 2);
    ctx.lineWidth = 1.5 * ringWidth;
    ctx.strokeStyle = p.over;
    ctx.setLineDash?.([3 * ringWidth, 2.5 * ringWidth]);
    ctx.stroke();
    ctx.setLineDash?.([]);
  }
  ctx.restore();
}

/**
 * Draws labels on top with subtle halo for legibility. Sizes are in screen pixels, divided by the zoom: zooming in
 * spreads the nodes apart but keeps the text at a readable size, instead of growing it until it covers the graph.
 */
function drawLabels({ ctx, palette: p, k }: DrawTarget, labels: readonly NodeLabel[]): void {
  const screenPx = Math.min(LABEL_MAX_SCREEN_PX, 11.5 * Math.pow(Math.max(0.25, k), 0.55));
  const fontPx = screenPx / k;
  const gap = 3 / k;
  // Labels the user asked for (active, its neighbours, matches, "show all") come first and are
  // always drawn; the rest are drawn biggest node first, skipping any that would overlap.
  const sorted = [...labels].sort(
    (a, b) =>
      Number(b.emphasized) - Number(a.emphasized) ||
      Number(b.required) - Number(a.required) ||
      b.node.radius - a.node.radius,
  );
  const placed: { x0: number; y0: number; x1: number; y1: number }[] = [];
  ctx.textAlign = 'center';
  ctx.textBaseline = 'top';
  for (const { node, emphasized, required } of sorted) {
    ctx.save();
    ctx.font = `${emphasized ? '600' : '500'} ${fontPx}px system-ui, -apple-system, sans-serif`;
    const ly = node.y + node.radius + gap;
    const width = ctx.measureText?.(node.label)?.width ?? node.label.length * fontPx * 0.6;
    const box = {
      x0: node.x - width / 2 - gap,
      y0: ly - gap,
      x1: node.x + width / 2 + gap,
      y1: ly + fontPx * 1.2 + gap,
    };
    const overlaps = placed.some(
      (b) => box.x0 < b.x1 && box.x1 > b.x0 && box.y0 < b.y1 && box.y1 > b.y0,
    );
    if (required || !overlaps) {
      placed.push(box);
      ctx.lineWidth = 3 / k;
      ctx.strokeStyle = p.surface;
      ctx.strokeText(node.label, node.x, ly);
      ctx.fillStyle = emphasized ? p.primary : p.fg;
      ctx.fillText(node.label, node.x, ly);
    }
    ctx.restore();
  }
}

/**
 * High-performance Canvas + D3 force-directed architecture dependency graph.
 * Uses `requestAnimationFrame`-coalesced Canvas drawing, `d3.quadtree` hit-testing,
 * batched path strokes, and level-of-detail (LOD) label/arrow culling for smooth 60fps zoom & pan.
 */
@Component({
  selector: 'app-architecture-graph-canvas',
  imports: [IconComponent, RouterLink],
  templateUrl: './architecture-graph-canvas.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class ArchitectureGraphCanvasComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostEl = inject(ElementRef<HTMLElement>);

  readonly modules = input.required<readonly ModuleMetrics[]>();
  readonly types = input.required<readonly TypeMetrics[]>();
  readonly moduleEdges = input.required<readonly ArchitectureEdge[]>();
  readonly typeEdges = input.required<readonly ArchitectureEdge[]>();
  readonly moduleCycles = input<readonly DependencyCycle[]>([]);
  readonly typeCycles = input<readonly DependencyCycle[]>([]);
  /** The project's coupling and cohesion maximums per language; the rules' defaults when missing. */
  readonly limits = input<readonly ArchitectureLimits[]>([]);
  readonly granularity = input<ArchitectureGraphGranularity>('modules');
  readonly searchQuery = input('');
  readonly filterToMatches = input(false);
  /** Only what is in a dependency cycle. */
  readonly cyclesOnly = input(false);
  readonly showAllLabels = input(false);
  readonly isFullscreen = input(false);
  /** The selected node's id, kept in the query string by the page. */
  readonly selectedId = input<string | null>(null);
  /** For the link to a type's findings; none when either is missing. */
  readonly projectId = input<string | undefined>(undefined);
  readonly analysisId = input<string | undefined>(undefined);

  readonly toggleFullscreen = output<void>();
  readonly selectedIdChange = output<string | null>();
  /** Asks the page to search for a module or type by name. */
  readonly searchFor = output<string>();

  private readonly containerRef = viewChild<ElementRef<HTMLDivElement>>('canvasContainer');
  private readonly canvasRef = viewChild<ElementRef<HTMLCanvasElement>>('graphCanvas');

  protected readonly selectedNode = signal<ArchGraphNode | null>(null);
  protected readonly hoveredNode = signal<ArchGraphNode | null>(null);
  protected readonly zoomPercent = signal(100);
  protected readonly truncatedCount = signal(0);

  private simulation: Simulation<ArchGraphNode, ArchGraphLink> | null = null;
  private zoomBehavior: ZoomBehavior<HTMLCanvasElement, unknown> | null = null;
  private transform: ZoomTransform = zoomIdentity;
  private nodes: ArchGraphNode[] = [];
  private nodeById = new Map<string, ArchGraphNode>();
  private links: ArchGraphLink[] = [];
  private adjacency = new Map<string, { out: Set<string>; in: Set<string> }>();
  private tree: Quadtree<ArchGraphNode> | null = null;
  private palette: Palette = readPalette(this.hostEl.nativeElement);

  private width = DEFAULT_WIDTH;
  private height = DEFAULT_HEIGHT;
  private rafId: number | null = null;
  private isDragging = false;
  /** Fit the graph to the screen as the layout settles, until the user zooms or pans. */
  private autoFit = true;
  private hasDragged = false;
  private resizeObserver: ResizeObserver | null = null;
  private themeObserver: MutationObserver | null = null;

  protected readonly graphStats = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const matchCount = q
      ? this.nodes.filter(
          (n) => n.label.toLowerCase().includes(q) || n.id.toLowerCase().includes(q),
        ).length
      : 0;
    return {
      nodeCount: this.nodes.length,
      edgeCount: this.links.length,
      matchCount,
    };
  });

  protected readonly hasEdges = computed(() =>
    this.granularity() === 'modules' ? this.moduleEdges().length > 0 : this.typeEdges().length > 0,
  );

  /** The legend's colour key: by distance for modules, by the project's limits for types. */
  protected readonly healthLegend = computed(() => {
    if (this.granularity() === 'modules') {
      return {
        within: `D < ${DISTANCE_NEAR}`,
        near: `D ${DISTANCE_NEAR}–${DISTANCE_FAR}`,
        over: `D ≥ ${DISTANCE_FAR}`,
      };
    }
    const languages = [...new Set(this.types().map((t) => t.language))];
    const limits = languages.map((l) => limitsFor(this.limits(), l));
    const same = limits.every(
      (l) => l.maxCoupling === limits[0]?.maxCoupling && l.maxLcom4 === limits[0]?.maxLcom4,
    );
    const describe = (l: ArchitectureLimits) => `Ce > ${l.maxCoupling} or LCOM4 > ${l.maxLcom4}`;
    return {
      within: 'Within limits',
      near:
        same && limits[0] ? `Ce ≥ ${nearCoupling(limits[0].maxCoupling)}` : 'Close to the Ce limit',
      over:
        same && limits[0]
          ? describe(limits[0])
          : limits.map((l) => `${languageLabel(l.language)}: ${describe(l)}`).join(' · '),
    };
  });

  /** What the selected node depends on and what depends on it. */
  protected readonly inspector = computed(() => {
    const node = this.selectedNode();
    if (!node) return null;
    const adjacency = this.adjacency.get(node.id);
    const describe = (ids: Iterable<string>): NodeNeighbour[] =>
      [...ids]
        .map((id) => this.nodeById.get(id))
        .filter((n): n is ArchGraphNode => n !== undefined)
        .map((n) => ({
          id: n.id,
          label: n.label,
          inCycle: node.cycle !== undefined && n.cycle === node.cycle,
        }))
        .sort((a, b) => Number(b.inCycle) - Number(a.inCycle) || a.label.localeCompare(b.label));
    const dependsOn = describe(adjacency?.out ?? []);
    const usedBy = describe(adjacency?.in ?? []);
    return {
      node,
      dependsOn: dependsOn.slice(0, MAX_NEIGHBOURS),
      moreDependsOn: Math.max(0, dependsOn.length - MAX_NEIGHBOURS),
      usedBy: usedBy.slice(0, MAX_NEIGHBOURS),
      moreUsedBy: Math.max(0, usedBy.length - MAX_NEIGHBOURS),
      cycleSize:
        node.cycle === undefined
          ? 0
          : this.nodes.filter((n) => n.cycle === node.cycle && n.language === node.language).length,
    };
  });

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.simulation?.stop();
      this.resizeObserver?.disconnect();
      this.themeObserver?.disconnect();
      if (this.rafId !== null) {
        cancelAnimationFrame(this.rafId);
      }
    });

    // Rebuild graph data and simulation when inputs change.
    effect(() => {
      const source: GraphSource = {
        granularity: this.granularity(),
        modules: this.modules(),
        types: this.types(),
        moduleEdges: this.moduleEdges(),
        typeEdges: this.typeEdges(),
        cycles: this.granularity() === 'modules' ? this.moduleCycles() : this.typeCycles(),
        limits: this.limits(),
        cyclesOnly: this.cyclesOnly(),
        matching: this.filterToMatches() ? this.searchQuery().trim().toLowerCase() : '',
      };
      // Read apart, so that typing in the search redraws the matches even when it does not filter.
      this.searchQuery();

      untracked(() => {
        this.rebuildGraph(source);
        this.applySelectedId(this.selectedId());
      });
    });

    // Follow the selection the page keeps in the query string.
    effect(() => {
      const id = this.selectedId();
      untracked(() => this.applySelectedId(id));
    });

    // Redraw when display-only toggles change without restarting simulation.
    effect(() => {
      this.searchQuery();
      this.showAllLabels();
      this.selectedNode();
      this.hoveredNode();
      untracked(() => this.scheduleDraw());
    });

    // Initialize canvas observers once viewChild is ready.
    effect((onCleanup) => {
      const container = this.containerRef()?.nativeElement;
      const canvas = this.canvasRef()?.nativeElement;
      if (!container || !canvas) return;

      this.setupCanvas(container, canvas);
      onCleanup(() => {
        this.resizeObserver?.disconnect();
        this.themeObserver?.disconnect();
      });
    });
  }

  private setupCanvas(container: HTMLDivElement, canvas: HTMLCanvasElement): void {
    this.palette = readPalette(this.hostEl.nativeElement);

    const updateSize = () => {
      const rect = container.getBoundingClientRect();
      this.width = Math.max(320, Math.floor(rect.width));
      this.height = Math.max(320, Math.floor(rect.height));
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      canvas.width = Math.floor(this.width * dpr);
      canvas.height = Math.floor(this.height * dpr);
      canvas.style.width = `${this.width}px`;
      canvas.style.height = `${this.height}px`;
      this.scheduleDraw();
    };

    updateSize();
    this.resizeObserver = new ResizeObserver(updateSize);
    this.resizeObserver.observe(container);

    // Watch `<html data-theme>` changes so Canvas colors stay in sync with light/dark theme.
    this.themeObserver = new MutationObserver(() => {
      this.palette = readPalette(this.hostEl.nativeElement);
      this.scheduleDraw();
    });
    this.themeObserver.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });

    const zoomBeh = zoom<HTMLCanvasElement, unknown>()
      .scaleExtent([MIN_ZOOM_SCALE, MAX_ZOOM_SCALE])
      .filter((event) => {
        // Allow wheel zoom and background pan; let drag behavior handle node drags.
        if (event.type === 'wheel') return true;
        if (event.type === 'mousedown') {
          const [gx, gy] = this.screenToGraph(event.offsetX, event.offsetY);
          return !this.findNodeAt(gx, gy);
        }
        return !event.button;
      })
      .on('zoom', (event) => {
        if (event.sourceEvent) this.autoFit = false;
        this.transform = event.transform;
        this.zoomPercent.set(Math.round(this.transform.k * 100));
        this.scheduleDraw();
      });

    this.zoomBehavior = zoomBeh;

    let draggedNode: ArchGraphNode | null = null;
    const dragBeh = drag<HTMLCanvasElement, unknown>()
      .subject((event) => {
        const [gx, gy] = this.screenToGraph(event.x, event.y);
        return this.findNodeAt(gx, gy) ?? undefined;
      })
      .on('start', (event) => {
        draggedNode = event.subject as ArchGraphNode | null;
        if (!draggedNode) return;
        this.isDragging = true;
        this.hasDragged = false;
        if (!event.active) this.simulation?.alphaTarget(0.25).restart();
        draggedNode.fx = draggedNode.x;
        draggedNode.fy = draggedNode.y;
      })
      .on('drag', (event) => {
        if (!draggedNode) return;
        this.hasDragged = true;
        const [gx, gy] = this.screenToGraph(event.x, event.y);
        draggedNode.fx = gx;
        draggedNode.fy = gy;
        this.scheduleDraw();
      })
      .on('end', (event) => {
        if (!draggedNode) return;
        if (!event.active) this.simulation?.alphaTarget(0);
        draggedNode.fx = null;
        draggedNode.fy = null;
        draggedNode = null;
        this.isDragging = false;
        this.rebuildQuadtree();
      });

    const sel = select(canvas);
    sel.call(dragBeh).call(zoomBeh).on('dblclick.zoom', null);

    canvas.addEventListener('mousemove', (e) => {
      if (this.isDragging) return;
      const [gx, gy] = this.screenToGraph(e.offsetX, e.offsetY);
      const hit = this.findNodeAt(gx, gy);
      const prev = this.hoveredNode();
      if (hit?.id !== prev?.id) {
        this.hoveredNode.set(hit);
        canvas.style.cursor = hit ? 'pointer' : 'grab';
        this.scheduleDraw();
      }
    });

    canvas.addEventListener('mouseleave', () => {
      if (this.hoveredNode()) {
        this.hoveredNode.set(null);
        canvas.style.cursor = 'grab';
        this.scheduleDraw();
      }
    });

    canvas.addEventListener('click', (e) => {
      if (this.hasDragged) {
        this.hasDragged = false;
        return;
      }
      const [gx, gy] = this.screenToGraph(e.offsetX, e.offsetY);
      const hit = this.findNodeAt(gx, gy);
      this.selectNode(hit?.id === this.selectedNode()?.id ? null : hit);
    });

    this.scheduleDraw();
  }

  private screenToGraph(sx: number, sy: number): [number, number] {
    return [(sx - this.transform.x) / this.transform.k, (sy - this.transform.y) / this.transform.k];
  }

  private findNodeAt(gx: number, gy: number): ArchGraphNode | null {
    if (!this.tree) return null;
    const maxRadius = 26 / Math.max(0.25, this.transform.k);
    const candidate = this.tree.find(gx, gy, maxRadius);
    if (!candidate) return null;
    const dx = candidate.x - gx;
    const dy = candidate.y - gy;
    const hitR = candidate.radius + 4 / Math.max(0.4, this.transform.k);
    return dx * dx + dy * dy <= hitR * hitR ? candidate : null;
  }

  private rebuildQuadtree(): void {
    this.tree = quadtree<ArchGraphNode>()
      .x((d) => d.x)
      .y((d) => d.y)
      .addAll(this.nodes);
  }

  private rebuildGraph(source: GraphSource): void {
    this.simulation?.stop();
    this.selectedNode.set(null);
    this.hoveredNode.set(null);

    const membership = cycleMembership(source.cycles);
    const built = buildNodes(source, (language, id) => membership.get(`${language}:${id}`));
    this.truncatedCount.set(built.truncatedCount);
    const ids = new Set(built.nodes.map((n) => n.id));
    const allEdges = source.granularity === 'modules' ? source.moduleEdges : source.typeEdges;
    const { nodes, edges } = keepMatches(
      built.nodes,
      allEdges.filter((e) => ids.has(e.source) && ids.has(e.target)),
      source.matching,
    );

    this.nodes = nodes;
    this.nodeById = new Map(nodes.map((n) => [n.id, n]));
    this.links = edges.map((e) => ({
      source: e.source,
      target: e.target,
      sourceId: e.source,
      targetId: e.target,
      weight: e.weight,
      inCycle: isCycleEdge(e, membership),
    }));

    this.adjacency = new Map();
    for (const n of this.nodes) {
      this.adjacency.set(n.id, { out: new Set(), in: new Set() });
    }
    for (const l of this.links) {
      this.adjacency.get(l.sourceId)?.out.add(l.targetId);
      this.adjacency.get(l.targetId)?.in.add(l.sourceId);
    }

    if (this.nodes.length === 0) {
      this.tree = null;
      this.scheduleDraw();
      return;
    }

    const isLarge = this.nodes.length > 150;
    const sim = forceSimulation<ArchGraphNode>(this.nodes)
      .force(
        'link',
        forceLink<ArchGraphNode, ArchGraphLink>(this.links)
          .id((d) => d.id)
          .distance(isLarge ? 70 : 100)
          .strength(0.35),
      )
      .force(
        'charge',
        forceManyBody<ArchGraphNode>()
          .strength(isLarge ? -120 : -240)
          .theta(0.9),
      )
      .force('center', forceCenter(0, 0))
      .force('collide', forceCollide<ArchGraphNode>((d) => d.radius + 6).iterations(1))
      .force('x', forceX<ArchGraphNode>(0).strength(0.05))
      .force('y', forceY<ArchGraphNode>(0).strength(0.05))
      .alphaDecay(isLarge ? 0.05 : 0.03)
      .velocityDecay(0.4);

    // Pre-settle large graphs slightly so initial frame is already readable.
    if (isLarge) {
      sim.stop();
      for (let i = 0; i < 45; i++) sim.tick();
      this.rebuildQuadtree();
      this.fitToScreen(false);
      sim.alpha(0.35).restart();
    } else {
      this.rebuildQuadtree();
      this.fitToScreen(false);
    }

    this.autoFit = true;
    let tickCount = 0;
    sim.on('tick', () => {
      tickCount++;
      if (tickCount % 6 === 0) {
        this.rebuildQuadtree();
      }
      if (this.autoFit && tickCount % 25 === 0) {
        this.frameView();
      }
      this.scheduleDraw();
    });
    sim.on('end', () => {
      this.rebuildQuadtree();
      if (this.autoFit) this.frameView();
      this.scheduleDraw();
    });

    this.simulation = sim;
    this.scheduleDraw();
  }

  protected zoomIn(): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas || !this.zoomBehavior) return;
    select(canvas).transition().duration(180).call(this.zoomBehavior.scaleBy, 1.35);
  }

  protected zoomOut(): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas || !this.zoomBehavior) return;
    select(canvas)
      .transition()
      .duration(180)
      .call(this.zoomBehavior.scaleBy, 1 / 1.35);
  }

  protected fitToScreen(animate = true): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas || !this.zoomBehavior || this.nodes.length === 0) return;

    let minX = Infinity;
    let maxX = -Infinity;
    let minY = Infinity;
    let maxY = -Infinity;
    for (const n of this.nodes) {
      if (n.x - n.radius < minX) minX = n.x - n.radius;
      if (n.x + n.radius > maxX) maxX = n.x + n.radius;
      if (n.y - n.radius < minY) minY = n.y - n.radius;
      if (n.y + n.radius > maxY) maxY = n.y + n.radius;
    }

    const bw = Math.max(1, maxX - minX);
    const bh = Math.max(1, maxY - minY);
    const pad = 48;
    const scale = Math.max(
      MIN_ZOOM_SCALE,
      Math.min(1.6, Math.min((this.width - pad * 2) / bw, (this.height - pad * 2) / bh)),
    );
    const cx = (minX + maxX) / 2;
    const cy = (minY + maxY) / 2;
    const next = zoomIdentity
      .translate(this.width / 2 - cx * scale, this.height / 2 - cy * scale)
      .scale(scale);

    if (animate) {
      select(canvas).transition().duration(220).call(this.zoomBehavior.transform, next);
    } else {
      select(canvas).call(this.zoomBehavior.transform, next);
    }
  }

  /** While the layout settles: the selected node in view, else the whole graph. */
  private frameView(): void {
    const selected = this.selectedNode();
    if (selected) this.centerOn(selected, false);
    else this.fitToScreen(false);
  }

  /** Pans so a node sits in the middle of what the inspector leaves visible. */
  private centerOn(node: ArchGraphNode, animate = true): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas || !this.zoomBehavior) return;
    const k = Math.max(this.transform.k, 0.7);
    const visibleWidth = Math.max(200, this.width - INSPECTOR_WIDTH);
    const next = zoomIdentity
      .translate(visibleWidth / 2 - node.x * k, this.height / 2 - node.y * k)
      .scale(k);
    if (animate) {
      select(canvas).transition().duration(220).call(this.zoomBehavior.transform, next);
    } else {
      select(canvas).call(this.zoomBehavior.transform, next);
    }
  }

  protected clearSelection(): void {
    this.selectNode(null);
  }

  /** Selects a neighbour listed in the inspector, and brings it into view. */
  protected selectById(id: string): void {
    const node = this.nodeById.get(id) ?? null;
    this.selectNode(node);
    if (node) this.centerOn(node);
  }

  private selectNode(node: ArchGraphNode | null): void {
    this.selectedNode.set(node);
    this.scheduleDraw();
    if ((node?.id ?? null) !== this.selectedId()) {
      this.selectedIdChange.emit(node?.id ?? null);
    }
  }

  private applySelectedId(id: string | null): void {
    const node = id ? (this.nodeById.get(id) ?? null) : null;
    if (node?.id !== this.selectedNode()?.id) {
      this.selectedNode.set(node);
      this.scheduleDraw();
      // Selected from outside the canvas (the address, the main sequence): bring it into view.
      if (node && !this.autoFit) this.centerOn(node);
    }
  }

  private scheduleDraw(): void {
    if (this.rafId !== null) return;
    this.rafId = requestAnimationFrame(() => {
      this.rafId = null;
      this.draw();
    });
  }

  private draw(): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const p = this.palette;
    const k = this.transform.k;

    ctx.save();
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.fillStyle = p.surface;
    ctx.fillRect(0, 0, this.width, this.height);

    ctx.translate(this.transform.x, this.transform.y);
    ctx.scale(k, k);

    const active = this.hoveredNode() ?? this.selectedNode();
    this.drawEdges({ ctx, palette: p, k }, active);

    const showAll = this.showAllLabels();
    const autoLabels = this.nodes.length <= 40 || k >= 0.85;
    const query = this.searchQuery().trim().toLowerCase();
    const labels: NodeLabel[] = [];
    for (const node of this.nodes) {
      const emphasis = this.emphasisOf(node, active, query);
      drawNode({ ctx, palette: p, k }, node, emphasis);

      const emphasized = emphasis.isActive || emphasis.isMatch;
      const required = showAll || emphasized || emphasis.isNeighbor;
      if (required || autoLabels) labels.push({ node, emphasized, required });
    }
    drawLabels({ ctx, palette: p, k }, labels);

    ctx.restore();
  }

  private emphasisOf(
    node: ArchGraphNode,
    active: ArchGraphNode | null,
    query: string,
  ): NodeEmphasis {
    const neighbours = active ? this.adjacency.get(active.id) : undefined;
    const isActive = active?.id === node.id;
    const isNeighbor = !!neighbours && (neighbours.out.has(node.id) || neighbours.in.has(node.id));
    const isMatch = query !== '' && matchesQuery(node, query);
    let alpha = 1;
    if (active) alpha = isActive || isNeighbor ? 1 : 0.18;
    else if (query && !isMatch) alpha = 0.22;
    return { isActive, isNeighbor, isMatch, alpha };
  }

  /** Draws the edges in a few batches, so thousands of them render in a few stroke() calls. */
  private drawEdges(target: DrawTarget, active: ArchGraphNode | null): void {
    const { palette: p, k } = target;
    if (active) {
      const outgoing = this.links.filter((l) => l.sourceId === active.id);
      const incoming = this.links.filter(
        (l) => l.targetId === active.id && l.sourceId !== active.id,
      );
      const dimmed = this.links.filter((l) => l.sourceId !== active.id && l.targetId !== active.id);
      drawEdgeBatch(target, dimmed, { color: p.line, alpha: 0.14, lineWidth: 1 });
      drawEdgeBatch(target, outgoing, {
        color: p.primary,
        alpha: 0.9,
        lineWidth: 2,
        withArrows: true,
      });
      drawEdgeBatch(target, incoming, {
        color: p.fgMuted,
        alpha: 0.9,
        lineWidth: 2,
        withArrows: true,
        dashed: true,
      });
      return;
    }

    drawEdgeBatch(
      target,
      this.links.filter((l) => !l.inCycle),
      {
        color: p.line,
        alpha: 0.65,
        lineWidth: 1.25,
        withArrows: k >= 0.55 && this.links.length <= 400,
      },
    );
    // Edges that close a dependency cycle: red and dashed, with arrows, so they read without colour too.
    drawEdgeBatch(
      target,
      this.links.filter((l) => l.inCycle),
      { color: p.over, alpha: 0.85, lineWidth: 1.75, withArrows: k >= 0.4, dashed: true },
    );
  }
}
