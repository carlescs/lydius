import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  linkedSignal,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  drag,
  forceCenter,
  forceCollide,
  forceLink,
  forceManyBody,
  forceSimulation,
  forceX,
  forceY,
  select,
  Simulation,
  SimulationLinkDatum,
  SimulationNodeDatum,
  zoom,
  ZoomBehavior,
  zoomIdentity,
  ZoomTransform,
} from 'd3';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { Severity } from '../../../../models/analysis.model';
import { DependencyFilter, DependencyItem, ECOSYSTEM_LABELS } from '../../models/dependency.model';
import {
  buildDiagramData,
  DiagramData,
  DiagramNode,
  filterDiagramData,
} from '../../services/dependency-graph';

interface SimNode extends SimulationNodeDatum {
  readonly id: number;
  readonly data: DiagramNode;
  x: number;
  y: number;
}

interface SimLink extends SimulationLinkDatum<SimNode> {
  readonly id: string;
  readonly sourceId: number;
  readonly targetId: number;
}

const SEVERITY_CSS_VAR: Record<Severity, string> = {
  Critical: 'var(--color-severity-critical)',
  High: 'var(--color-severity-high)',
  Medium: 'var(--color-severity-medium)',
  Low: 'var(--color-severity-low)',
  Info: 'var(--color-severity-info)',
};

const DEFAULT_WIDTH = 800;
const DEFAULT_HEIGHT = 600;
const AUTO_LABEL_THRESHOLD = 60;
const ZOOM_LABEL_THRESHOLD = 0.9;
const MAX_ZOOM_SCALE = 8;
const LARGE_GRAPH_THRESHOLD = 200;
const LABEL_EMPHASIS_SCALE = 1.1;

/** How a link looks in each highlight state (see `linkState`). */
const LINK_STYLES = {
  outgoing: { stroke: 'var(--color-primary)', width: '2', opacity: '0.95', marker: 'outgoing' },
  incoming: {
    stroke: 'var(--color-severity-high)',
    width: '2',
    opacity: '0.95',
    marker: 'incoming',
  },
  dimmed: { stroke: 'var(--color-line)', width: '1.25', opacity: '0.12', marker: 'muted' },
  match: { stroke: 'var(--color-primary)', width: '1.25', opacity: '0.75', marker: 'outgoing' },
  faded: { stroke: 'var(--color-line)', width: '1.25', opacity: '0.14', marker: 'muted' },
  normal: { stroke: 'var(--color-line)', width: '1.25', opacity: '0.75', marker: 'muted' },
} as const;

type LinkState = keyof typeof LINK_STYLES;

/** Label size and offset (in SVG units) at a zoom scale, so labels stay legible on screen. */
function labelMetrics(scale: number): { fontPx: number; offsetPx: number; strokePx: number } {
  const safeScale = Math.max(scale, 0.15);
  const fontPx =
    safeScale >= 1
      ? Math.min(14, 11.5 + (safeScale - 1) * 1.2) / safeScale
      : Math.min(16, 11.5 / Math.pow(safeScale, 0.45));
  const gapPx = 3 / Math.max(0.5, safeScale);
  return {
    fontPx,
    offsetPx: fontPx * 0.95 + gapPx,
    strokePx: Math.min(4.5, 3.2 / Math.max(0.4, safeScale)),
  };
}

/** What the graph highlights right now. */
interface Highlight {
  readonly activeId: number | null;
  readonly selectedId: number | null;
  /** The active package and its neighbours. */
  readonly connectedIds: ReadonlySet<number>;
  readonly hasSearch: boolean;
  readonly searchMatches: ReadonlySet<number>;
  readonly showAllLabels: boolean;
  readonly emphasizeLabels: boolean;
}

/** How a package is drawn under the current highlight. */
interface NodeLook {
  readonly opacity: string;
  readonly isMatch: boolean;
  readonly haloStroke: string;
  readonly haloWidth: string;
  readonly haloDash: string | null;
  readonly labelShown: boolean;
  readonly labelStrong: boolean;
  readonly labelFill: string;
}

function nodeOpacity(
  data: DiagramNode,
  { activeId, hasSearch }: Highlight,
  isMatch: boolean,
  isConnected: boolean,
): string {
  if (activeId !== null) return isConnected || isMatch ? '1' : '0.18';
  if (hasSearch) return isMatch ? '1' : '0.22';
  return data.isMatch ? '1' : '0.65';
}

function haloStroke(data: DiagramNode, isFocused: boolean, isMatch: boolean): string {
  if (isFocused) return 'var(--color-fg)';
  if (isMatch) {
    return data.item.isDirect && !data.worstAdvisory ? 'var(--color-fg)' : 'var(--color-primary)';
  }
  return data.worstBelow ? SEVERITY_CSS_VAR[data.worstBelow] : 'none';
}

function nodeLook({ id, data }: SimNode, highlight: Highlight): NodeLook {
  const isMatch = highlight.hasSearch && highlight.searchMatches.has(id);
  const isConnected = highlight.activeId !== null && highlight.connectedIds.has(id);
  const isFocused = id === highlight.selectedId || id === highlight.activeId;
  const labelStrong = isMatch || isConnected;
  return {
    opacity: nodeOpacity(data, highlight, isMatch, isConnected),
    isMatch,
    haloStroke: haloStroke(data, isFocused, isMatch),
    haloWidth: isFocused || isMatch ? '2.25' : '1.5',
    haloDash: isFocused || isMatch || !data.worstBelow ? null : '3 2',
    labelShown:
      highlight.showAllLabels ||
      labelStrong ||
      data.item.isDirect ||
      data.worstAdvisory !== undefined,
    labelStrong,
    labelFill:
      highlight.emphasizeLabels || labelStrong ? 'var(--color-fg)' : 'var(--color-fg-muted)',
  };
}

/** Sets an attribute or inline style only when it differs from what was last written. */
function setAttr(el: Element, name: string, value: string | null): void {
  if (value === null) {
    if (el.hasAttribute(name)) el.removeAttribute(name);
  } else if (el.getAttribute(name) !== value) {
    el.setAttribute(name, value);
  }
}

/**
 * Interactive force-directed (gravity layout) dependency graph diagram.
 * Nodes are packages; directed arrows (`A → B`) show that `A` depends on `B`.
 * Supports searching (highlighting matches in place) and filtering (showing only matching packages
 * and optionally their outgoing dependencies).
 */
@Component({
  selector: 'app-dependency-graph',
  imports: [RouterLink, IconComponent, SeverityBadgeComponent],
  templateUrl: './dependency-graph.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class DependencyGraphComponent {
  private readonly destroyRef = inject(DestroyRef);

  /** All dependencies of the analysis (filtered by page-level controls first). */
  readonly items = input.required<readonly DependencyItem[]>();
  readonly filter = input.required<DependencyFilter>();
  /** For links to the advisories' findings. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  /** Unified search query from the page toolbar. */
  readonly searchQuery = input('');
  /** Whether to hide packages not matching `searchQuery`. */
  readonly filterToMatches = input(false);
  /** When `filterToMatches` is true, also show outgoing dependencies of matches. */
  readonly includeDependencies = input(false);
  /** Show all package labels regardless of zoom level or node count. */
  readonly showAllLabels = input(false);
  /** Controlled by the parent workspace container when expanded to full screen. */
  readonly isFullscreen = input(false);
  /** Whether page-level filters are active (to offer recovery when no nodes match). */
  readonly hasPageFilters = input(false);

  readonly clearSearch = output<void>();
  readonly showAllPackages = output<void>();
  readonly clearFilters = output<void>();
  readonly matchCountChange = output<number>();
  readonly zoomPercentChange = output<number>();

  private readonly canvasRef = viewChild<ElementRef<HTMLDivElement>>('canvas');
  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('svg');
  private readonly viewportRef = viewChild<ElementRef<SVGGElement>>('viewport');

  /** Base graph after page-level filters (ecosystem, lockfile, vulnerableOnly). */
  readonly baseData = computed<DiagramData>(() => buildDiagramData(this.items(), this.filter()));

  protected readonly normalizedQuery = computed(() => this.searchQuery().trim().toLowerCase());
  protected readonly hasSearchQuery = computed(() => this.normalizedQuery().length > 0);

  /**
   * Nodes & links currently rendered in the diagram.
   * When Filter is off, returns `baseData()` directly so typing a search only updates visual
   * highlights without rebuilding or restarting the physics simulation.
   */
  readonly graphData = computed<DiagramData>(() => {
    const base = this.baseData();
    const q = this.normalizedQuery();
    if (!q || !this.filterToMatches()) return base;
    return filterDiagramData(base, q, this.includeDependencies());
  });

  readonly searchMatches = computed<readonly DiagramNode[]>(() => {
    const q = this.normalizedQuery();
    if (!q) return [];
    return this.graphData().nodes.filter((n) => n.item.name.toLowerCase().includes(q));
  });

  protected readonly searchMatchIds = computed<ReadonlySet<number>>(
    () => new Set(this.searchMatches().map((n) => n.id)),
  );

  private readonly searchMatchIndex = linkedSignal<string, number>({
    source: this.normalizedQuery,
    computation: () => 0,
  });

  protected readonly viewportSize = signal({ width: DEFAULT_WIDTH, height: DEFAULT_HEIGHT });
  protected readonly selectedId = signal<number | null>(null);
  protected readonly hoveredId = signal<number | null>(null);
  readonly zoomScale = signal(1);
  readonly zoomPercent = computed(() => Math.round(this.zoomScale() * 100));
  /** Zoom thresholds that change which labels show and how; zooming between them restyles nothing. */
  private readonly zoomRevealsLabels = computed(() => this.zoomScale() >= ZOOM_LABEL_THRESHOLD);
  private readonly zoomEmphasizesLabels = computed(() => this.zoomScale() >= LABEL_EMPHASIS_SCALE);

  protected readonly activeId = computed(() => this.hoveredId() ?? this.selectedId());

  protected readonly selectedNode = computed(() => {
    const id = this.selectedId();
    return id === null ? undefined : this.graphData().byId.get(id);
  });

  protected readonly selectedChildren = computed(() => {
    const node = this.selectedNode();
    if (!node) return [];
    const byId = this.graphData().byId;
    return node.childIds.map((id) => byId.get(id)).filter((n): n is DiagramNode => n !== undefined);
  });

  protected readonly selectedParents = computed(() => {
    const node = this.selectedNode();
    if (!node) return [];
    const byId = this.graphData().byId;
    return node.parentIds
      .map((id) => byId.get(id))
      .filter((n): n is DiagramNode => n !== undefined);
  });

  protected readonly tooltip = computed(() => {
    this.zoomScale();
    const id = this.hoveredId();
    if (id === null) return undefined;
    const node = this.graphData().byId.get(id);
    const sim = this.simNodesById.get(id);
    if (!node || !sim) return undefined;
    const [sx, sy] = this.currentTransform.apply([sim.x, sim.y]);
    const { width, height } = this.viewportSize();
    const x = Math.min(Math.max(sx, 144), Math.max(144, width - 144));
    const y = sy < 110 ? sy + node.radius + 14 : Math.max(8, sy - node.radius - 12);
    const above = sy >= 110;
    return {
      node,
      ecosystemLabel: ECOSYSTEM_LABELS[node.item.ecosystem] ?? node.item.ecosystem,
      x,
      y: Math.min(y, Math.max(8, height - 16)),
      above,
    };
  });

  protected readonly summary = computed(() => {
    const { nodes, links } = this.graphData();
    if (nodes.length === 0) return 'Dependency graph: no matching packages.';
    const vulnerable = nodes.filter((n) => n.worstAdvisory !== undefined).length;
    return `Dependency graph showing ${nodes.length} packages and ${links.length} dependency relationships${vulnerable > 0 ? `, ${vulnerable} with advisories` : ''}.`;
  });

  private simulation: Simulation<SimNode, SimLink> | null = null;
  private zoomBehavior: ZoomBehavior<SVGSVGElement, unknown> | null = null;
  private currentTransform: ZoomTransform = zoomIdentity;
  private userTransformed = false;
  private simNodes: SimNode[] = [];
  private simNodesById = new Map<number, SimNode>();
  private simLinks: SimLink[] = [];
  private nodeElements: SVGGElement[] = [];
  private linkElements: SVGLineElement[] = [];
  /** Last highlight state written to each element, so updates touch only what changed. */
  private readonly renderedState = new WeakMap<Element, string>();
  private renderPositionsFn: (() => void) | null = null;
  private refitFrameId: number | null = null;

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.stopSimulation();
      if (this.refitFrameId !== null && typeof cancelAnimationFrame === 'function') {
        cancelAnimationFrame(this.refitFrameId);
      }
    });

    effect(() => {
      this.isFullscreen();
      untracked(() => this.refitAfterLayoutChange());
    });

    effect(() => {
      this.matchCountChange.emit(this.searchMatches().length);
    });

    effect(() => {
      this.zoomPercentChange.emit(this.zoomPercent());
    });

    // Observe the diagram container's dimensions so centering and fit-to-view adapt on resize.
    effect((onCleanup) => {
      const el = this.canvasRef()?.nativeElement;
      if (!el) return;
      const updateSize = (w: number, h: number) => {
        if (w > 0 && h > 0) {
          this.viewportSize.set({ width: Math.round(w), height: Math.round(h) });
        }
      };
      updateSize(el.clientWidth, el.clientHeight);
      if (typeof ResizeObserver === 'undefined') return;
      const observer = new ResizeObserver(([entry]) => {
        updateSize(entry.contentRect.width, entry.contentRect.height);
      });
      observer.observe(el);
      onCleanup(() => observer.disconnect());
    });

    // Attach zoom behavior once the SVG element is present.
    effect(() => {
      const svgEl = this.svgRef()?.nativeElement;
      const viewportEl = this.viewportRef()?.nativeElement;
      if (!svgEl || !viewportEl) return;

      const behavior = zoom<SVGSVGElement, unknown>()
        .extent(() => {
          const { width, height } = this.viewportSize();
          return [
            [0, 0],
            [width, height],
          ];
        })
        .scaleExtent([0.15, MAX_ZOOM_SCALE])
        .on('zoom', (event) => {
          this.currentTransform = event.transform;
          viewportEl.setAttribute('transform', event.transform.toString());
          if (event.sourceEvent) {
            this.userTransformed = true;
          }
          this.zoomScale.set(event.transform.k);
        });

      select(svgEl).call(behavior).on('dblclick.zoom', null);
      this.zoomBehavior = behavior;
    });

    // Rebuild the D3 simulation whenever the displayed graph data changes.
    effect(() => {
      const data = this.graphData();
      const svgEl = this.svgRef()?.nativeElement;
      const viewportEl = this.viewportRef()?.nativeElement;
      if (!svgEl || !viewportEl) return;

      untracked(() => {
        if (this.selectedId() !== null && !data.byId.has(this.selectedId()!)) {
          this.selectedId.set(null);
        }
        if (this.hoveredId() !== null && !data.byId.has(this.hoveredId()!)) {
          this.hoveredId.set(null);
        }
        this.userTransformed = false;
        this.buildSimulation(data, viewportEl);
      });
    });

    // Update highlighting, search matches, and label visibility without restarting the simulation.
    effect(() => {
      const active = this.activeId();
      const hasSearch = this.hasSearchQuery();
      const matches = this.searchMatchIds();
      const showAll = this.showAllLabels();
      const zoomReveals = this.zoomRevealsLabels();
      const zoomEmphasizes = this.zoomEmphasizesLabels();
      this.selectedId();
      if (!this.viewportRef()) return;
      this.applyVisualState(active, hasSearch, matches, showAll, zoomReveals, zoomEmphasizes);
    });

    // Label size follows every zoom step: set once on the nodes layer, inherited by all labels.
    effect(() => {
      const scale = this.zoomScale();
      const viewportEl = this.viewportRef()?.nativeElement;
      if (!viewportEl) return;
      this.applyLabelMetrics(viewportEl, scale);
    });
  }

  stepMatch(delta: number): void {
    const matches = this.searchMatches();
    if (matches.length === 0) return;
    const current = this.searchMatchIndex();
    const nextIndex = (current + delta + matches.length) % matches.length;
    this.searchMatchIndex.set(nextIndex);
    this.selectPackage(matches[nextIndex].id);
  }

  focusFirstOrNextMatch(): void {
    const matches = this.searchMatches();
    if (matches.length === 0) return;
    const selected = this.selectedId();
    const idx = matches.findIndex((m) => m.id === selected);
    const nextIndex = idx >= 0 ? (idx + 1) % matches.length : 0;
    this.searchMatchIndex.set(nextIndex);
    this.selectPackage(matches[nextIndex].id);
  }

  zoomIn(): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior) return;
    this.userTransformed = true;
    select(svgEl).transition().duration(180).call(this.zoomBehavior.scaleBy, 1.35);
  }

  zoomOut(): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior) return;
    this.userTransformed = true;
    select(svgEl).transition().duration(180).call(this.zoomBehavior.scaleBy, 0.74);
  }

  fitToView(animate = true): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior || this.simNodes.length === 0) return;

    const { width, height } = this.viewportSize();
    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;
    for (const n of this.simNodes) {
      const pad = n.data.radius + 28;
      if (n.x - pad < minX) minX = n.x - pad;
      if (n.y - pad < minY) minY = n.y - pad;
      if (n.x + pad > maxX) maxX = n.x + pad;
      if (n.y + pad > maxY) maxY = n.y + pad;
    }

    const boundsW = Math.max(1, maxX - minX);
    const boundsH = Math.max(1, maxY - minY);
    const scale = Math.min(1.8, Math.max(0.2, 0.88 * Math.min(width / boundsW, height / boundsH)));
    const tx = width / 2 - scale * ((minX + maxX) / 2);
    const ty = height / 2 - scale * ((minY + maxY) / 2);
    const next = zoomIdentity.translate(tx, ty).scale(scale);

    const sel = select(svgEl);
    if (animate && !this.prefersReducedMotion()) {
      sel.transition().duration(250).call(this.zoomBehavior.transform, next);
    } else {
      sel.call(this.zoomBehavior.transform, next);
    }
  }

  resetLayout(): void {
    this.userTransformed = false;
    for (const n of this.simNodes) {
      n.fx = null;
      n.fy = null;
    }
    const { width, height } = this.viewportSize();
    const cx = width / 2;
    const cy = height / 2;
    this.simulation
      ?.force(
        'gravityX',
        forceX<SimNode>(cx).strength((d) => (d.data.item.isDirect ? 0.1 : 0.055)),
      )
      .force(
        'gravityY',
        forceY<SimNode>(cy).strength((d) => (d.data.item.isDirect ? 0.1 : 0.055)),
      )
      .force('center', forceCenter<SimNode>(cx, cy).strength(0.05));

    if (this.prefersReducedMotion() || this.simNodes.length > LARGE_GRAPH_THRESHOLD) {
      this.simulation?.alpha(0.9).stop();
      this.simulation?.tick(120);
      this.renderPositions();
    } else {
      this.simulation?.alpha(0.9).restart();
    }
    this.fitToView(true);
  }

  refitAfterLayoutChange(): void {
    if (typeof requestAnimationFrame !== 'function') return;
    if (this.refitFrameId !== null && typeof cancelAnimationFrame === 'function') {
      cancelAnimationFrame(this.refitFrameId);
    }
    this.refitFrameId = requestAnimationFrame(() => {
      this.refitFrameId = null;
      const el = this.canvasRef()?.nativeElement;
      if (el && el.clientWidth > 0 && el.clientHeight > 0) {
        this.viewportSize.set({
          width: Math.round(el.clientWidth),
          height: Math.round(el.clientHeight),
        });
      }
      if (!this.userTransformed) {
        this.fitToView(false);
      }
    });
  }

  protected selectPackage(id: number): void {
    this.selectedId.set(id);
    this.centerOnNode(id);
  }

  protected clearSelection(): void {
    this.selectedId.set(null);
  }

  protected onBackgroundClick(event: MouseEvent): void {
    if (event.target === this.svgRef()?.nativeElement) {
      this.selectedId.set(null);
    }
  }

  protected onCanvasKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape' && this.selectedId() !== null) {
      this.selectedId.set(null);
    }
  }

  private centerOnNode(id: number): void {
    const svgEl = this.svgRef()?.nativeElement;
    const node = this.simNodesById.get(id);
    if (!svgEl || !this.zoomBehavior || !node) return;
    const { width, height } = this.viewportSize();
    const scale = Math.max(this.currentTransform.k, 1.35);
    const next = zoomIdentity
      .translate(width / 2 - node.x * scale, height / 2 - node.y * scale)
      .scale(scale);
    this.userTransformed = true;
    const sel = select(svgEl);
    if (this.prefersReducedMotion()) {
      sel.call(this.zoomBehavior.transform, next);
    } else {
      sel.transition().duration(250).call(this.zoomBehavior.transform, next);
    }
  }

  private buildSimulation(data: DiagramData, viewportEl: SVGGElement): void {
    this.stopSimulation();

    const viewport = select(viewportEl);
    const linksLayer = viewport.select<SVGGElement>('g.links');
    const nodesLayer = viewport.select<SVGGElement>('g.nodes');

    if (data.nodes.length === 0) {
      this.simNodes = [];
      this.simNodesById = new Map();
      this.simLinks = [];
      this.nodeElements = [];
      this.linkElements = [];
      this.renderPositionsFn = null;
      linksLayer.selectAll('*').remove();
      nodesLayer.selectAll('*').remove();
      return;
    }

    const { width, height } = this.viewportSize();
    const cx = width / 2;
    const cy = height / 2;

    // Seed positions in a wide golden-angle spiral so clusters separate cleanly from tick 1.
    const goldenAngle = Math.PI * (3 - Math.sqrt(5));
    this.simNodes = data.nodes.map((node, i): SimNode => {
      const angle = i * goldenAngle;
      const dist = (node.item.isDirect ? 36 : 105) + Math.sqrt(i) * 30;
      return {
        id: node.id,
        data: node,
        x: cx + Math.cos(angle) * dist,
        y: cy + Math.sin(angle) * dist,
      };
    });
    this.simNodesById = new Map(this.simNodes.map((n) => [n.id, n]));

    this.simLinks = data.links.map((l) => ({
      id: l.id,
      source: l.sourceId,
      target: l.targetId,
      sourceId: l.sourceId,
      targetId: l.targetId,
    }));

    const linkSel = linksLayer
      .selectAll<SVGLineElement, SimLink>('line.graph-link')
      .data(this.simLinks, (d) => d.id)
      .join('line')
      .attr('class', 'graph-link')
      .attr('stroke-linecap', 'round');

    const nodeSel = nodesLayer
      .selectAll<SVGGElement, SimNode>('g.graph-node')
      .data(this.simNodes, (d) => String(d.id))
      .join((enter) => {
        const g = enter
          .append('g')
          .attr('class', 'graph-node')
          .attr('tabindex', '0')
          .attr('role', 'button')
          .style('cursor', 'pointer');

        g.append('circle').attr('class', 'node-halo').attr('fill', 'none');
        g.append('circle').attr('class', 'node-core');
        g.append('text')
          .attr('class', 'node-label')
          .attr('text-anchor', 'middle')
          .style('pointer-events', 'none')
          // Size and offset come from the nodes layer (`applyLabelMetrics`), so zooming
          // updates one element instead of every label.
          .style('transform', 'translateY(var(--dep-label-offset))')
          .style('paint-order', 'stroke')
          .style('stroke', 'var(--color-surface)')
          .style('stroke-width', 'var(--dep-label-stroke)')
          .style('stroke-linejoin', 'round');
        return g;
      });

    nodeSel
      .attr('aria-label', (d) => this.nodeAriaLabel(d.data))
      .on('mouseenter', (_event, d) => this.hoveredId.set(d.id))
      .on('mouseleave', (_event, d) => {
        if (this.hoveredId() === d.id) this.hoveredId.set(null);
      })
      .on('focus', (_event, d) => this.hoveredId.set(d.id))
      .on('blur', (_event, d) => {
        if (this.hoveredId() === d.id) this.hoveredId.set(null);
      })
      .on('click', (event: MouseEvent, d) => {
        event.stopPropagation();
        this.selectedId.update((current) => (current === d.id ? null : d.id));
      })
      .on('keydown', (event: KeyboardEvent, d) => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          event.stopPropagation();
          this.selectedId.update((current) => (current === d.id ? null : d.id));
        } else if (event.key === 'Escape') {
          this.selectedId.set(null);
        }
      });

    nodeSel
      .select<SVGCircleElement>('circle.node-core')
      .attr('r', (d) => d.data.radius)
      .attr('fill', (d) => this.nodeFill(d.data))
      .attr('stroke', (d) => this.nodeStroke(d.data))
      .attr('stroke-width', (d) => (d.data.worstAdvisory || d.data.item.isDirect ? 2 : 1.5));

    nodeSel.select<SVGCircleElement>('circle.node-halo').attr('r', (d) => d.data.radius + 4.5);

    nodeSel
      .select<SVGTextElement>('text.node-label')
      .attr('y', (d) => d.data.radius)
      .text((d) => d.data.item.name);

    this.nodeElements = nodeSel.nodes();
    this.linkElements = linkSel.nodes();

    const simulation = forceSimulation<SimNode>(this.simNodes)
      .force(
        'link',
        forceLink<SimNode, SimLink>(this.simLinks)
          .id((d) => d.id)
          .distance((l) => {
            const s = this.simNodesById.get(l.sourceId);
            const t = this.simNodesById.get(l.targetId);
            const maxDeg = Math.max(s?.data.degree ?? 0, t?.data.degree ?? 0);
            return (s?.data.radius ?? 8) + (t?.data.radius ?? 8) + 56 + Math.min(maxDeg, 12) * 3;
          })
          .strength(0.65),
      )
      .force(
        'charge',
        forceManyBody<SimNode>()
          .strength((d) => -210 - Math.min(d.data.degree, 20) * 18)
          .distanceMax(520),
      )
      .force(
        'gravityX',
        forceX<SimNode>(cx).strength((d) => (d.data.item.isDirect ? 0.1 : 0.055)),
      )
      .force(
        'gravityY',
        forceY<SimNode>(cy).strength((d) => (d.data.item.isDirect ? 0.1 : 0.055)),
      )
      .force(
        'collide',
        forceCollide<SimNode>((d) => d.data.radius + 18)
          .strength(0.85)
          // Each iteration walks a quadtree of every node per tick; large graphs settle fine with one.
          .iterations(this.simNodes.length > LARGE_GRAPH_THRESHOLD ? 1 : 3),
      )
      .force('center', forceCenter<SimNode>(cx, cy).strength(0.05));

    const dragBehavior = drag<SVGGElement, SimNode>()
      .clickDistance(4)
      .on('start', (event, d) => {
        if (!event.active) simulation.alphaTarget(0.3).restart();
        d.fx = d.x;
        d.fy = d.y;
      })
      .on('drag', (event, d) => {
        d.fx = event.x;
        d.fy = event.y;
      })
      .on('end', (event, d) => {
        if (!event.active) simulation.alphaTarget(0);
        d.fx = null;
        d.fy = null;
      });

    nodeSel.call(dragBehavior);

    const links = this.simLinks;
    const linkElements = this.linkElements;
    const nodes = this.simNodes;
    const nodeElements = this.nodeElements;
    const round = (v: number) => String(Math.round(v * 100) / 100);
    // Plain loops over cached elements: this runs every animation frame while the layout settles.
    const renderTick = () => {
      for (let i = 0; i < links.length; i++) {
        const l = links[i];
        const s = l.source as SimNode;
        const t = l.target as SimNode;
        const dx = t.x - s.x;
        const dy = t.y - s.y;
        const dist = Math.hypot(dx, dy);
        const minLen = s.data.radius + t.data.radius + 7;
        const line = linkElements[i];
        if (dist > minLen) {
          const ux = dx / dist;
          const uy = dy / dist;
          line.setAttribute('x1', round(s.x + ux * (s.data.radius + 2)));
          line.setAttribute('y1', round(s.y + uy * (s.data.radius + 2)));
          line.setAttribute('x2', round(t.x - ux * (t.data.radius + 5)));
          line.setAttribute('y2', round(t.y - uy * (t.data.radius + 5)));
        } else {
          line.setAttribute('x1', round(s.x));
          line.setAttribute('y1', round(s.y));
          line.setAttribute('x2', round(t.x));
          line.setAttribute('y2', round(t.y));
        }
      }
      for (let i = 0; i < nodes.length; i++) {
        const d = nodes[i];
        nodeElements[i].setAttribute('transform', `translate(${round(d.x)},${round(d.y)})`);
      }
    };

    this.renderPositionsFn = renderTick;
    this.simulation = simulation;

    if (this.prefersReducedMotion() || this.simNodes.length > LARGE_GRAPH_THRESHOLD) {
      simulation.stop();
      simulation.tick(160);
      renderTick();
      simulation.on('tick', renderTick);
      this.fitToView(false);
    } else {
      simulation.tick(45);
      renderTick();
      this.fitToView(false);
      simulation
        .alpha(0.55)
        .on('tick', renderTick)
        .on('end', () => {
          if (!this.userTransformed) {
            this.fitToView(true);
          }
        })
        .restart();
    }

    this.applyLabelMetrics(viewportEl, this.zoomScale());
    this.applyVisualState(
      this.activeId(),
      this.hasSearchQuery(),
      this.searchMatchIds(),
      this.showAllLabels(),
      this.zoomRevealsLabels(),
      this.zoomEmphasizesLabels(),
    );
  }

  private renderPositions(): void {
    this.renderPositionsFn?.();
  }

  private applyLabelMetrics(viewportEl: SVGGElement, scale: number): void {
    const { fontPx, offsetPx, strokePx } = labelMetrics(scale);
    const layer = viewportEl.querySelector<SVGGElement>('g.nodes');
    if (!layer) return;
    layer.style.fontSize = `${fontPx.toFixed(2)}px`;
    layer.style.setProperty('--dep-label-offset', `${offsetPx.toFixed(2)}px`);
    layer.style.setProperty('--dep-label-stroke', `${strokePx.toFixed(2)}px`);
  }

  /**
   * Highlights the active package, its neighbours and search matches. Each element's state is
   * compared with what was last written, so hovering across a large graph only touches the
   * elements whose look changes.
   */
  private applyVisualState(
    activeId: number | null,
    hasSearch: boolean,
    searchMatches: ReadonlySet<number>,
    showAllLabels: boolean,
    zoomRevealsLabels: boolean,
    zoomEmphasizesLabels: boolean,
  ): void {
    const activeNode = activeId === null ? undefined : this.graphData().byId.get(activeId);
    const highlight: Highlight = {
      activeId,
      selectedId: this.selectedId(),
      connectedIds: new Set(
        activeNode ? [activeNode.id, ...activeNode.childIds, ...activeNode.parentIds] : [],
      ),
      hasSearch,
      searchMatches,
      showAllLabels:
        showAllLabels || this.simNodes.length <= AUTO_LABEL_THRESHOLD || zoomRevealsLabels,
      emphasizeLabels: zoomEmphasizesLabels,
    };
    this.simLinks.forEach((link, i) =>
      this.applyLinkState(
        this.linkElements[i],
        this.linkState(link, activeId, hasSearch, searchMatches),
      ),
    );
    this.simNodes.forEach((node, i) =>
      this.applyNodeLook(this.nodeElements[i], nodeLook(node, highlight)),
    );
  }

  private applyLinkState(el: SVGLineElement, state: LinkState): void {
    if (this.renderedState.get(el) === state) return;
    this.renderedState.set(el, state);
    const style = LINK_STYLES[state];
    el.setAttribute('stroke', style.stroke);
    el.setAttribute('stroke-width', style.width);
    el.setAttribute('stroke-opacity', style.opacity);
    el.setAttribute('marker-end', `url(#dep-arrow-${style.marker})`);
  }

  private applyNodeLook(el: SVGGElement, look: NodeLook): void {
    const state = Object.values(look).join('|');
    if (this.renderedState.get(el) === state) return;
    this.renderedState.set(el, state);

    setAttr(el, 'data-search-match', look.isMatch ? 'true' : null);
    el.style.opacity = look.opacity;
    const halo = el.firstElementChild as SVGCircleElement;
    setAttr(halo, 'stroke', look.haloStroke);
    setAttr(halo, 'stroke-width', look.haloWidth);
    setAttr(halo, 'stroke-dasharray', look.haloDash);
    const label = el.lastElementChild as SVGTextElement;
    label.style.display = look.labelShown ? '' : 'none';
    label.style.fontWeight = look.labelStrong ? '600' : '500';
    setAttr(label, 'fill', look.labelFill);
  }

  private linkState(
    l: SimLink,
    activeId: number | null,
    hasSearch: boolean,
    searchMatches: ReadonlySet<number>,
  ): LinkState {
    if (activeId !== null) {
      if (l.sourceId === activeId) return 'outgoing';
      if (l.targetId === activeId) return 'incoming';
      return 'dimmed';
    }
    if (hasSearch) {
      return searchMatches.has(l.sourceId) || searchMatches.has(l.targetId) ? 'match' : 'faded';
    }
    return 'normal';
  }

  private nodeFill(node: DiagramNode): string {
    if (node.worstAdvisory) return SEVERITY_CSS_VAR[node.worstAdvisory];
    if (node.item.isDirect) return 'var(--color-primary)';
    return 'var(--color-surface-muted)';
  }

  private nodeStroke(node: DiagramNode): string {
    if (node.worstAdvisory || node.item.isDirect) return 'var(--color-surface)';
    return 'var(--color-fg-muted)';
  }

  private nodeAriaLabel(node: DiagramNode): string {
    const kind = node.item.isDirect ? 'direct' : 'transitive';
    const adv = node.worstAdvisory ? `, ${node.worstAdvisory.toLowerCase()} advisory` : '';
    return `${node.item.name} ${node.item.version} (${kind}${adv})`;
  }

  private prefersReducedMotion(): boolean {
    return (
      typeof window !== 'undefined' &&
      typeof window.matchMedia === 'function' &&
      window.matchMedia('(prefers-reduced-motion: reduce)').matches
    );
  }

  private stopSimulation(): void {
    this.simulation?.stop();
    this.simulation = null;
  }
}
