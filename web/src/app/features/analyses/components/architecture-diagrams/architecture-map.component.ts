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
import { RouterLink } from '@angular/router';
import { select, zoom, ZoomBehavior, zoomIdentity, ZoomTransform } from 'd3';
import { IconComponent } from '../../../../components/icon/icon.component';
import {
  ArchitectureHealth,
  DISTANCE_FAR,
  DISTANCE_NEAR,
  languageLabel,
  limitsFor,
  nearCoupling,
} from '../../models/architecture-health';
import {
  ArchitectureEdge,
  ArchitectureLevel,
  ArchitectureLimits,
  DependencyCycle,
  ModuleMetrics,
  TypeMetrics,
} from '../../models/architecture.model';
import {
  ArchitectureMapLayout,
  buildArchitectureMapLayout,
  MapEdge,
  MapNode,
} from './architecture-map-layout';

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

interface MapNeighbour {
  readonly id: string;
  readonly label: string;
  readonly inCycle: boolean;
}

const DEFAULT_WIDTH = 900;
const DEFAULT_HEIGHT = 560;
const MIN_ZOOM_SCALE = 0.08;
const MAX_ZOOM_SCALE = 6;
const MAX_NEIGHBOURS = 8;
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

/**
 * SonarQube-inspired hierarchical architecture map:
 * - Recursively nests modules or types inside their namespace/directory containers.
 * - Orders siblings left-to-right from orchestrators to foundational sinks.
 * - Supports pan/zoom, semantic detail, edge tracing on hover/selection, and container zoom.
 */
@Component({
  selector: 'app-architecture-map',
  imports: [IconComponent, RouterLink],
  templateUrl: './architecture-map.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class ArchitectureMapComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostEl = inject(ElementRef<HTMLElement>);

  readonly modules = input.required<readonly ModuleMetrics[]>();
  readonly types = input.required<readonly TypeMetrics[]>();
  readonly moduleEdges = input.required<readonly ArchitectureEdge[]>();
  readonly typeEdges = input.required<readonly ArchitectureEdge[]>();
  readonly moduleCycles = input<readonly DependencyCycle[]>([]);
  readonly typeCycles = input<readonly DependencyCycle[]>([]);
  readonly limits = input<readonly ArchitectureLimits[]>([]);
  readonly granularity = input<ArchitectureLevel>('modules');
  readonly searchQuery = input('');
  readonly cyclesOnly = input(false);
  readonly showAllEdges = input(false);
  readonly isFullscreen = input(false);
  readonly selectedId = input<string | null>(null);
  readonly projectId = input<string | undefined>(undefined);
  readonly analysisId = input<string | undefined>(undefined);

  readonly toggleFullscreen = output<void>();
  readonly selectedIdChange = output<string | null>();
  readonly searchFor = output<string>();

  private readonly containerRef = viewChild<ElementRef<HTMLDivElement>>('mapContainer');
  private readonly canvasRef = viewChild<ElementRef<HTMLCanvasElement>>('mapCanvas');

  protected readonly selectedNode = signal<MapNode | null>(null);
  protected readonly hoveredNode = signal<MapNode | null>(null);
  protected readonly zoomPercent = signal(100);

  private zoomBehavior: ZoomBehavior<HTMLCanvasElement, unknown> | null = null;
  private transform: ZoomTransform = zoomIdentity;
  private palette: Palette = readPalette(this.hostEl.nativeElement);
  private width = DEFAULT_WIDTH;
  private height = DEFAULT_HEIGHT;
  private rafId: number | null = null;
  private resizeObserver: ResizeObserver | null = null;
  private themeObserver: MutationObserver | null = null;

  protected readonly layout = computed<ArchitectureMapLayout>(() =>
    buildArchitectureMapLayout({
      granularity: this.granularity(),
      modules: this.modules(),
      types: this.types(),
      moduleEdges: this.moduleEdges(),
      typeEdges: this.typeEdges(),
      moduleCycles: this.moduleCycles(),
      typeCycles: this.typeCycles(),
      limits: this.limits(),
      cyclesOnly: this.cyclesOnly(),
      searchQuery: this.searchQuery(),
    }),
  );

  protected readonly hasEdges = computed(() =>
    this.granularity() === 'modules' ? this.moduleEdges().length > 0 : this.typeEdges().length > 0,
  );

  protected readonly mapStats = computed(() => {
    const l = this.layout();
    const q = this.searchQuery().trim().toLowerCase();
    const matchCount = q
      ? l.leaves.filter(
          (n) => n.label.toLowerCase().includes(q) || n.fullName.toLowerCase().includes(q),
        ).length
      : 0;
    return {
      leafCount: l.leaves.length,
      containerCount: l.containers.length,
      edgeCount: l.edges.length,
      truncatedCount: l.truncatedCount,
      matchCount,
    };
  });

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

  protected readonly inspector = computed(() => {
    const node = this.selectedNode();
    if (!node) return null;
    const l = this.layout();
    const leafSet = new Set(node.leafIds);

    const outIds = new Set<string>();
    const inIds = new Set<string>();
    for (const e of l.edges) {
      if (leafSet.has(e.source) && !leafSet.has(e.target)) outIds.add(e.target);
      if (leafSet.has(e.target) && !leafSet.has(e.source)) inIds.add(e.source);
    }

    const describe = (ids: Iterable<string>): MapNeighbour[] =>
      [...ids]
        .map((id) => l.nodeById.get(id))
        .filter((n): n is MapNode => n !== undefined)
        .map((n) => ({
          id: n.id,
          label: n.label,
          inCycle: node.cycle !== undefined && n.cycle === node.cycle,
        }))
        .sort((a, b) => Number(b.inCycle) - Number(a.inCycle) || a.label.localeCompare(b.label));

    const dependsOn = describe(outIds);
    const usedBy = describe(inIds);
    return {
      node,
      dependsOn: dependsOn.slice(0, MAX_NEIGHBOURS),
      moreDependsOn: Math.max(0, dependsOn.length - MAX_NEIGHBOURS),
      usedBy: usedBy.slice(0, MAX_NEIGHBOURS),
      moreUsedBy: Math.max(0, usedBy.length - MAX_NEIGHBOURS),
      cycleSize:
        node.cycle === undefined
          ? 0
          : l.leaves.filter((n) => n.cycle === node.cycle && n.language === node.language).length,
    };
  });

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.resizeObserver?.disconnect();
      this.themeObserver?.disconnect();
      if (this.rafId !== null) cancelAnimationFrame(this.rafId);
    });

    // Re-sync selected node and fit when layout changes.
    effect(() => {
      const l = this.layout();
      const id = this.selectedId();
      untracked(() => {
        const match = id ? (l.nodeById.get(id) ?? null) : null;
        this.selectedNode.set(match);
        this.hoveredNode.set(null);
        this.fitToScreen(false);
        this.scheduleDraw();
      });
    });

    // Follow external selectedId changes.
    effect(() => {
      const id = this.selectedId();
      untracked(() => {
        const match = id ? (this.layout().nodeById.get(id) ?? null) : null;
        if (match?.id !== this.selectedNode()?.id) {
          this.selectedNode.set(match);
          this.scheduleDraw();
        }
      });
    });

    // Redraw on display-only changes.
    effect(() => {
      this.searchQuery();
      this.showAllEdges();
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
      .on('zoom', (event) => {
        this.transform = event.transform;
        this.zoomPercent.set(Math.round(this.transform.k * 100));
        this.scheduleDraw();
      });

    this.zoomBehavior = zoomBeh;
    select(canvas).call(zoomBeh).on('dblclick.zoom', null);

    let downPos: [number, number] | null = null;
    canvas.addEventListener('mousedown', (e) => {
      downPos = [e.offsetX, e.offsetY];
    });

    canvas.addEventListener('mousemove', (e) => {
      const [gx, gy] = this.screenToMap(e.offsetX, e.offsetY);
      const hit = this.findNodeAt(gx, gy);
      if (hit?.id !== this.hoveredNode()?.id) {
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
      if (downPos) {
        const dx = e.offsetX - downPos[0];
        const dy = e.offsetY - downPos[1];
        if (dx * dx + dy * dy > 25) return;
      }
      const [gx, gy] = this.screenToMap(e.offsetX, e.offsetY);
      const hit = this.findNodeAt(gx, gy);
      this.selectNode(hit?.id === this.selectedNode()?.id ? null : hit);
    });

    canvas.addEventListener('dblclick', (e) => {
      const [gx, gy] = this.screenToMap(e.offsetX, e.offsetY);
      const hit = this.findNodeAt(gx, gy);
      if (hit) {
        this.selectNode(hit);
        this.zoomToNode(hit);
      } else {
        this.fitToScreen();
      }
    });

    this.fitToScreen(false);
    this.scheduleDraw();
  }

  private screenToMap(sx: number, sy: number): [number, number] {
    return [(sx - this.transform.x) / this.transform.k, (sy - this.transform.y) / this.transform.k];
  }

  /** Hit-tests leaves first, then deepest containers. */
  private findNodeAt(mx: number, my: number): MapNode | null {
    const l = this.layout();
    for (let i = l.leaves.length - 1; i >= 0; i--) {
      const n = l.leaves[i];
      if (
        mx >= n.rect.x &&
        mx <= n.rect.x + n.rect.width &&
        my >= n.rect.y &&
        my <= n.rect.y + n.rect.height
      ) {
        return n;
      }
    }
    for (let i = l.containers.length - 1; i >= 0; i--) {
      const c = l.containers[i];
      if (
        mx >= c.rect.x &&
        mx <= c.rect.x + c.rect.width &&
        my >= c.rect.y &&
        my <= c.rect.y + c.rect.height
      ) {
        return c;
      }
    }
    return null;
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
    const l = this.layout();
    if (!canvas || !this.zoomBehavior || l.width <= 0 || l.height <= 0) return;

    const pad = 32;
    const scale = Math.max(
      MIN_ZOOM_SCALE,
      Math.min(1.5, Math.min((this.width - pad * 2) / l.width, (this.height - pad * 2) / l.height)),
    );
    const tx = (this.width - l.width * scale) / 2;
    const ty = (this.height - l.height * scale) / 2;
    const next = zoomIdentity.translate(tx, ty).scale(scale);

    if (animate) {
      select(canvas).transition().duration(220).call(this.zoomBehavior.transform, next);
    } else {
      select(canvas).call(this.zoomBehavior.transform, next);
    }
  }

  protected zoomToNode(node: MapNode, animate = true): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas || !this.zoomBehavior) return;
    const pad = 48;
    const visibleWidth = this.selectedNode()
      ? Math.max(220, this.width - INSPECTOR_WIDTH)
      : this.width;
    const scale = Math.max(
      MIN_ZOOM_SCALE,
      Math.min(
        2.2,
        Math.min(
          (visibleWidth - pad * 2) / Math.max(1, node.rect.width),
          (this.height - pad * 2) / Math.max(1, node.rect.height),
        ),
      ),
    );
    const cx = node.rect.x + node.rect.width / 2;
    const cy = node.rect.y + node.rect.height / 2;
    const next = zoomIdentity
      .translate(visibleWidth / 2 - cx * scale, this.height / 2 - cy * scale)
      .scale(scale);

    if (animate) {
      select(canvas).transition().duration(240).call(this.zoomBehavior.transform, next);
    } else {
      select(canvas).call(this.zoomBehavior.transform, next);
    }
  }

  protected clearSelection(): void {
    this.selectNode(null);
  }

  protected selectById(id: string): void {
    const node = this.layout().nodeById.get(id) ?? null;
    this.selectNode(node);
    if (node) this.zoomToNode(node);
  }

  private selectNode(node: MapNode | null): void {
    this.selectedNode.set(node);
    this.selectedIdChange.emit(node?.id ?? null);
    this.scheduleDraw();
  }

  private scheduleDraw(): void {
    if (this.rafId !== null) return;
    this.rafId = requestAnimationFrame(() => {
      this.rafId = null;
      this.draw();
    });
  }

  private healthColor(health: ArchitectureHealth): string {
    return this.palette[health];
  }

  private draw(): void {
    const canvas = this.canvasRef()?.nativeElement;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    ctx.save();
    ctx.scale(dpr, dpr);
    ctx.fillStyle = this.palette.surface;
    ctx.fillRect(0, 0, this.width, this.height);

    const l = this.layout();
    if (l.leaves.length === 0) {
      ctx.restore();
      return;
    }

    ctx.translate(this.transform.x, this.transform.y);
    ctx.scale(this.transform.k, this.transform.k);

    const k = this.transform.k;
    const focus = this.selectedNode() ?? this.hoveredNode();
    const query = this.searchQuery().trim().toLowerCase();

    // Determine highlighted leaf ids when focused or searching
    const focusLeafSet = focus ? new Set(focus.leafIds) : null;
    const activeLeafIds = new Set<string>(focusLeafSet ?? []);
    const activeEdges: MapEdge[] = [];

    if (focusLeafSet) {
      for (const e of l.edges) {
        if (focusLeafSet.has(e.source) || focusLeafSet.has(e.target)) {
          activeEdges.push(e);
          activeLeafIds.add(e.source);
          activeLeafIds.add(e.target);
        }
      }
    }

    const matchesSearch = (n: MapNode): boolean =>
      Boolean(
        query &&
        (n.label.toLowerCase().includes(query) || n.fullName.toLowerCase().includes(query)),
      );

    // 1. Draw containers (sorted by depth ascending so parents are behind children)
    const sortedContainers = [...l.containers].sort((a, b) => a.depth - b.depth);
    for (const c of sortedContainers) {
      const isSelected = c.id === this.selectedNode()?.id;
      const isHovered = c.id === this.hoveredNode()?.id;
      const dimmed =
        (focusLeafSet !== null && !c.leafIds.some((id) => activeLeafIds.has(id))) ||
        (query !== '' && !c.leafIds.some((id) => matchesSearch(l.nodeById.get(id)!)));

      ctx.save();
      ctx.globalAlpha = dimmed ? 0.28 : 1;

      this.roundRect(ctx, c.rect.x, c.rect.y, c.rect.width, c.rect.height, 8);
      ctx.fillStyle = this.palette.surfaceMuted;
      ctx.globalAlpha = dimmed ? 0.15 : Math.min(0.85, 0.35 + c.depth * 0.12);
      ctx.fill();

      ctx.globalAlpha = dimmed ? 0.28 : 1;
      ctx.lineWidth = isSelected || isHovered ? 2 / Math.max(0.5, k) : 1 / Math.max(0.5, k);
      ctx.strokeStyle = isSelected
        ? this.palette.primary
        : c.cycle !== undefined
          ? this.palette.over
          : this.palette.line;
      if (c.cycle !== undefined && !isSelected) {
        ctx.setLineDash([5 / Math.max(0.5, k), 3 / Math.max(0.5, k)]);
      }
      ctx.stroke();
      ctx.setLineDash([]);

      // Container header text when readable on screen
      const screenH = c.rect.height * k;
      if (screenH >= 28) {
        const fontSize = Math.min(12, Math.max(9, 11.5 / Math.min(1.2, Math.max(0.5, k))));
        ctx.font = `600 ${fontSize}px system-ui, -apple-system, sans-serif`;
        ctx.fillStyle = isSelected ? this.palette.primary : this.palette.fg;
        ctx.textBaseline = 'middle';
        const headerY = c.rect.y + 13;
        const maxLabelW = c.rect.width - 20;
        if (maxLabelW > 24) {
          const text = this.truncateText(ctx, c.label, maxLabelW);
          ctx.fillText(text, c.rect.x + 10, headerY);
        }
      }

      ctx.restore();
    }

    // 2. Draw background edges (cycle edges always visible, or all edges when toggled)
    if (!focus) {
      const showAll = this.showAllEdges();
      for (const e of l.edges) {
        if (!showAll && !e.inCycle) continue;
        const s = l.nodeById.get(e.source);
        const t = l.nodeById.get(e.target);
        if (!s || !t) continue;

        ctx.save();
        ctx.strokeStyle = e.inCycle ? this.palette.over : this.palette.line;
        ctx.globalAlpha = e.inCycle ? 0.7 : 0.45;
        ctx.lineWidth = (e.inCycle ? 1.5 : 1) / Math.max(0.5, k);
        if (e.inCycle) {
          ctx.setLineDash([5 / Math.max(0.5, k), 3 / Math.max(0.5, k)]);
        }
        this.drawEdge(ctx, s, t, e.isBackward, false, k);
        ctx.restore();
      }
    }

    // 3. Draw leaves
    for (const n of l.leaves) {
      const isSelected = n.id === this.selectedNode()?.id;
      const isHovered = n.id === this.hoveredNode()?.id;
      const isSearchMatch = matchesSearch(n);
      const dimmed =
        (focusLeafSet !== null && !activeLeafIds.has(n.id)) || (query !== '' && !isSearchMatch);

      ctx.save();
      ctx.globalAlpha = dimmed ? 0.25 : 1;

      // Card fill
      this.roundRect(ctx, n.rect.x, n.rect.y, n.rect.width, n.rect.height, 6);
      ctx.fillStyle = this.palette.surface;
      ctx.fill();

      // Left health accent bar
      if (!n.isolated) {
        ctx.save();
        this.roundRect(ctx, n.rect.x, n.rect.y, n.rect.width, n.rect.height, 6);
        ctx.clip();
        ctx.fillStyle = this.healthColor(n.health);
        ctx.fillRect(n.rect.x, n.rect.y, 4, n.rect.height);
        ctx.restore();
      }

      // Card border
      this.roundRect(ctx, n.rect.x, n.rect.y, n.rect.width, n.rect.height, 6);
      ctx.lineWidth =
        isSelected || isHovered || isSearchMatch ? 2 / Math.max(0.5, k) : 1 / Math.max(0.5, k);
      ctx.strokeStyle =
        isSelected || isSearchMatch
          ? this.palette.primary
          : n.cycle !== undefined
            ? this.palette.over
            : n.health === 'over'
              ? this.palette.fg
              : this.palette.line;
      if (n.cycle !== undefined && !isSelected) {
        ctx.setLineDash([4 / Math.max(0.5, k), 3 / Math.max(0.5, k)]);
      }
      ctx.stroke();
      ctx.setLineDash([]);

      // Progressive detail labels
      const screenW = n.rect.width * k;
      if (screenW >= 46) {
        ctx.font = `600 11px system-ui, -apple-system, sans-serif`;
        ctx.fillStyle = this.palette.fg;
        ctx.textBaseline = 'middle';
        const maxW = n.rect.width - 18;
        const label = this.truncateText(ctx, n.label, maxW);
        ctx.fillText(label, n.rect.x + 10, n.rect.y + (screenW >= 84 ? 17 : n.rect.height / 2));

        if (screenW >= 84) {
          ctx.font = `500 10px ui-monospace, SFMono-Regular, monospace`;
          ctx.fillStyle = this.palette.fgMuted;
          const meta = `Ca ${n.ca} · Ce ${n.ce}`;
          ctx.fillText(this.truncateText(ctx, meta, maxW), n.rect.x + 10, n.rect.y + 34);
        }
      }

      ctx.restore();
    }

    // 4. Draw focused/selected edges on top with directional arrowheads
    if (focusLeafSet) {
      for (const e of activeEdges) {
        const s = l.nodeById.get(e.source);
        const t = l.nodeById.get(e.target);
        if (!s || !t) continue;
        const isOutgoing = focusLeafSet.has(e.source);

        ctx.save();
        ctx.strokeStyle = e.inCycle
          ? this.palette.over
          : isOutgoing
            ? this.palette.primary
            : this.palette.fgMuted;
        ctx.fillStyle = ctx.strokeStyle;
        ctx.lineWidth = 1.75 / Math.max(0.5, k);
        if (e.inCycle || !isOutgoing) {
          ctx.setLineDash([5 / Math.max(0.5, k), 3 / Math.max(0.5, k)]);
        }
        this.drawEdge(ctx, s, t, e.isBackward, true, k);
        ctx.restore();
      }
    }

    ctx.restore();
  }

  private drawEdge(
    ctx: CanvasRenderingContext2D,
    s: MapNode,
    t: MapNode,
    isBackward: boolean,
    withArrow: boolean,
    k: number,
  ): void {
    const sx = isBackward ? s.rect.x : s.rect.x + s.rect.width;
    const sy = s.rect.y + s.rect.height / 2;
    const tx = isBackward ? t.rect.x + t.rect.width : t.rect.x;
    const ty = t.rect.y + t.rect.height / 2;

    const dx = Math.max(36, Math.abs(tx - sx) * 0.45);
    const cp1x = isBackward ? sx - dx : sx + dx;
    const cp2x = isBackward ? tx + dx : tx - dx;
    const arcLift = isBackward ? -Math.min(48, Math.abs(sx - tx) * 0.2 + 24) : 0;

    ctx.beginPath();
    ctx.moveTo(sx, sy);
    ctx.bezierCurveTo(cp1x, sy + arcLift, cp2x, ty + arcLift, tx, ty);
    ctx.stroke();

    if (withArrow) {
      ctx.setLineDash([]);
      const angle = Math.atan2(ty - (ty + arcLift), tx - cp2x) || (isBackward ? Math.PI : 0);
      const len = 7 / Math.max(0.6, k);
      ctx.beginPath();
      ctx.moveTo(tx, ty);
      ctx.lineTo(tx - len * Math.cos(angle - 0.42), ty - len * Math.sin(angle - 0.42));
      ctx.lineTo(tx - len * Math.cos(angle + 0.42), ty - len * Math.sin(angle + 0.42));
      ctx.closePath();
      ctx.fill();
    }
  }

  private roundRect(
    ctx: CanvasRenderingContext2D,
    x: number,
    y: number,
    w: number,
    h: number,
    r: number,
  ): void {
    const radius = Math.min(r, w / 2, h / 2);
    ctx.beginPath();
    ctx.moveTo(x + radius, y);
    ctx.arcTo(x + w, y, x + w, y + h, radius);
    ctx.arcTo(x + w, y + h, x, y + h, radius);
    ctx.arcTo(x, y + h, x, y, radius);
    ctx.arcTo(x, y, x + w, y, radius);
    ctx.closePath();
  }

  private truncateText(ctx: CanvasRenderingContext2D, text: string, maxWidth: number): string {
    if (ctx.measureText(text).width <= maxWidth) return text;
    let lo = 0;
    let hi = text.length;
    while (lo < hi) {
      const mid = (lo + hi + 1) >> 1;
      if (ctx.measureText(text.slice(0, mid) + '…').width <= maxWidth) lo = mid;
      else hi = mid - 1;
    }
    return lo > 0 ? text.slice(0, lo) + '…' : '';
  }
}
