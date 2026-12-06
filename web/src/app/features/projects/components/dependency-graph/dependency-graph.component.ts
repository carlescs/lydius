import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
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
import { buildDiagramData, DiagramData, DiagramNode } from '../../services/dependency-graph';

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
const DEFAULT_HEIGHT = 560;
const AUTO_LABEL_THRESHOLD = 60;
const ZOOM_LABEL_THRESHOLD = 1.35;
const LARGE_GRAPH_THRESHOLD = 200;

/**
 * Interactive force-directed (gravity layout) dependency graph diagram.
 * Nodes are packages; directed arrows (`A → B`) show that `A` depends on `B`.
 * Direct dependencies feel stronger gravity toward the center while transitive dependencies
 * settle outward around the packages that pull them in.
 */
@Component({
  selector: 'app-dependency-graph',
  imports: [RouterLink, IconComponent, SeverityBadgeComponent],
  templateUrl: './dependency-graph.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependencyGraphComponent {
  private readonly destroyRef = inject(DestroyRef);

  /** All dependencies of the analysis (the diagram filters them itself). */
  readonly items = input.required<readonly DependencyItem[]>();
  readonly filter = input.required<DependencyFilter>();
  /** For links to the advisories' findings. */
  readonly analysisId = input.required<string>();

  private readonly canvasRef = viewChild<ElementRef<HTMLDivElement>>('canvas');
  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('svg');
  private readonly viewportRef = viewChild<ElementRef<SVGGElement>>('viewport');

  protected readonly graphData = computed<DiagramData>(() =>
    buildDiagramData(this.items(), this.filter()),
  );

  protected readonly viewportSize = signal({ width: DEFAULT_WIDTH, height: DEFAULT_HEIGHT });
  protected readonly selectedId = signal<number | null>(null);
  protected readonly hoveredId = signal<number | null>(null);
  protected readonly showAllLabels = signal(false);
  protected readonly zoomScale = signal(1);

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
    const x = Math.min(Math.max(sx, 110), Math.max(110, width - 110));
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

  constructor() {
    this.destroyRef.onDestroy(() => this.stopSimulation());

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
        .scaleExtent([0.15, 4])
        .on('zoom', (event) => {
          this.currentTransform = event.transform;
          select(viewportEl).attr('transform', event.transform.toString());
          if (event.sourceEvent) {
            this.userTransformed = true;
          }
          this.zoomScale.set(event.transform.k);
        });

      select(svgEl).call(behavior).on('dblclick.zoom', null);
      this.zoomBehavior = behavior;
    });

    // Rebuild the D3 simulation whenever the filtered graph data changes.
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

    // Update node/link highlighting and label visibility without restarting the simulation.
    effect(() => {
      const active = this.activeId();
      const showAll = this.showAllLabels();
      const scale = this.zoomScale();
      const viewportEl = this.viewportRef()?.nativeElement;
      if (!viewportEl) return;
      this.applyVisualState(viewportEl, active, showAll, scale);
    });
  }

  protected zoomIn(): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior) return;
    this.userTransformed = true;
    select(svgEl).transition().duration(180).call(this.zoomBehavior.scaleBy, 1.35);
  }

  protected zoomOut(): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior) return;
    this.userTransformed = true;
    select(svgEl).transition().duration(180).call(this.zoomBehavior.scaleBy, 0.74);
  }

  protected fitToView(animate = true): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl || !this.zoomBehavior || this.simNodes.length === 0) return;

    const { width, height } = this.viewportSize();
    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;
    for (const n of this.simNodes) {
      const pad = n.data.radius + 24;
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

  protected resetLayout(): void {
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
        forceX<SimNode>(cx).strength((d) => (d.data.item.isDirect ? 0.16 : 0.065)),
      )
      .force(
        'gravityY',
        forceY<SimNode>(cy).strength((d) => (d.data.item.isDirect ? 0.16 : 0.065)),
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

  protected toggleLabels(): void {
    this.showAllLabels.update((v) => !v);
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
    const scale = Math.max(this.currentTransform.k, 1);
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
      linksLayer.selectAll('*').remove();
      nodesLayer.selectAll('*').remove();
      return;
    }

    const { width, height } = this.viewportSize();
    const cx = width / 2;
    const cy = height / 2;

    // Seed positions in a golden-angle spiral so gravity layout converges quickly and cleanly.
    const goldenAngle = Math.PI * (3 - Math.sqrt(5));
    this.simNodes = data.nodes.map((node, i): SimNode => {
      const angle = i * goldenAngle;
      const dist = (node.item.isDirect ? 20 : 65) + Math.sqrt(i) * 20;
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

    // Bind links
    const linkSel = linksLayer
      .selectAll<SVGLineElement, SimLink>('line.graph-link')
      .data(this.simLinks, (d) => d.id)
      .join('line')
      .attr('class', 'graph-link')
      .attr('stroke-linecap', 'round');

    // Bind nodes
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
          .style('font-size', '11px')
          .style('font-weight', '500');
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

    nodeSel.select<SVGCircleElement>('circle.node-halo').attr('r', (d) => d.data.radius + 4);

    nodeSel
      .select<SVGTextElement>('text.node-label')
      .attr('y', (d) => d.data.radius + 13)
      .text((d) => d.data.item.name);

    const simulation = forceSimulation<SimNode>(this.simNodes)
      .force(
        'link',
        forceLink<SimNode, SimLink>(this.simLinks)
          .id((d) => d.id)
          .distance((l) => {
            const s = this.simNodesById.get(l.sourceId);
            const t = this.simNodesById.get(l.targetId);
            return (s?.data.radius ?? 8) + (t?.data.radius ?? 8) + 46;
          })
          .strength(0.65),
      )
      .force(
        'charge',
        forceManyBody<SimNode>()
          .strength((d) => -140 - Math.min(d.data.degree, 16) * 14)
          .distanceMax(420),
      )
      .force(
        'gravityX',
        forceX<SimNode>(cx).strength((d) => (d.data.item.isDirect ? 0.16 : 0.065)),
      )
      .force(
        'gravityY',
        forceY<SimNode>(cy).strength((d) => (d.data.item.isDirect ? 0.16 : 0.065)),
      )
      .force('collide', forceCollide<SimNode>((d) => d.data.radius + 8).iterations(2))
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

    const renderTick = () => {
      linkSel.each(function (l) {
        const s = l.source as SimNode;
        const t = l.target as SimNode;
        const dx = t.x - s.x;
        const dy = t.y - s.y;
        const dist = Math.hypot(dx, dy);
        const minLen = s.data.radius + t.data.radius + 7;
        const line = this as SVGLineElement;
        if (dist > minLen) {
          const ux = dx / dist;
          const uy = dy / dist;
          line.setAttribute('x1', String(s.x + ux * (s.data.radius + 2)));
          line.setAttribute('y1', String(s.y + uy * (s.data.radius + 2)));
          line.setAttribute('x2', String(t.x - ux * (t.data.radius + 5)));
          line.setAttribute('y2', String(t.y - uy * (t.data.radius + 5)));
        } else {
          line.setAttribute('x1', String(s.x));
          line.setAttribute('y1', String(s.y));
          line.setAttribute('x2', String(t.x));
          line.setAttribute('y2', String(t.y));
        }
      });

      nodeSel.attr('transform', (d) => `translate(${d.x},${d.y})`);
    };

    this.renderPositionsFn = renderTick;
    this.simulation = simulation;

    if (this.prefersReducedMotion() || this.simNodes.length > LARGE_GRAPH_THRESHOLD) {
      simulation.stop();
      simulation.tick(150);
      renderTick();
      simulation.on('tick', renderTick);
      this.fitToView(false);
    } else {
      simulation.tick(35);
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

    this.applyVisualState(viewportEl, this.activeId(), this.showAllLabels(), this.zoomScale());
  }

  private renderPositionsFn: (() => void) | null = null;

  private renderPositions(): void {
    this.renderPositionsFn?.();
  }

  private applyVisualState(
    viewportEl: SVGGElement,
    activeId: number | null,
    showAllLabels: boolean,
    scale: number,
  ): void {
    const viewport = select(viewportEl);
    const activeNode = activeId === null ? undefined : this.graphData().byId.get(activeId);
    const connectedIds = new Set<number>();
    if (activeNode) {
      connectedIds.add(activeNode.id);
      for (const id of activeNode.childIds) connectedIds.add(id);
      for (const id of activeNode.parentIds) connectedIds.add(id);
    }

    const totalNodes = this.simNodes.length;
    const autoShowAll = totalNodes <= AUTO_LABEL_THRESHOLD || scale >= ZOOM_LABEL_THRESHOLD;

    viewport
      .selectAll<SVGLineElement, SimLink>('line.graph-link')
      .attr('stroke', (l) => {
        if (activeId === null) return 'var(--color-line)';
        if (l.sourceId === activeId) return 'var(--color-primary)';
        if (l.targetId === activeId) return 'var(--color-severity-high)';
        return 'var(--color-line)';
      })
      .attr('stroke-width', (l) =>
        activeId !== null && (l.sourceId === activeId || l.targetId === activeId) ? 2 : 1.25,
      )
      .attr('stroke-opacity', (l) => {
        if (activeId === null) return 0.75;
        return l.sourceId === activeId || l.targetId === activeId ? 0.95 : 0.12;
      })
      .attr('marker-end', (l) => {
        if (activeId === null) return 'url(#dep-arrow-muted)';
        if (l.sourceId === activeId) return 'url(#dep-arrow-outgoing)';
        if (l.targetId === activeId) return 'url(#dep-arrow-incoming)';
        return 'url(#dep-arrow-muted)';
      });

    const selected = this.selectedId();

    const nodes = viewport.selectAll<SVGGElement, SimNode>('g.graph-node');
    nodes.style('opacity', (d) => {
      if (activeId !== null) {
        return connectedIds.has(d.id) ? 1 : 0.2;
      }
      return d.data.isMatch ? 1 : 0.65;
    });

    nodes
      .select<SVGCircleElement>('circle.node-halo')
      .attr('stroke', (d) => {
        if (d.id === selected || d.id === activeId) return 'var(--color-fg)';
        if (d.data.worstBelow) return SEVERITY_CSS_VAR[d.data.worstBelow];
        return 'none';
      })
      .attr('stroke-width', (d) => (d.id === selected || d.id === activeId ? 2 : 1.5))
      .attr('stroke-dasharray', (d) =>
        d.id !== selected && d.id !== activeId && d.data.worstBelow ? '3 2' : null,
      );

    nodes
      .select<SVGTextElement>('text.node-label')
      .style('display', (d) => {
        if (showAllLabels || autoShowAll) return null;
        if (activeId !== null && connectedIds.has(d.id)) return null;
        if (d.data.item.isDirect || d.data.worstAdvisory !== undefined) return null;
        return 'none';
      })
      .attr('fill', (d) =>
        activeId !== null && connectedIds.has(d.id) ? 'var(--color-fg)' : 'var(--color-fg-muted)',
      )
      .style('paint-order', 'stroke')
      .style('stroke', 'var(--color-surface)')
      .style('stroke-width', '3px')
      .style('stroke-linejoin', 'round');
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
