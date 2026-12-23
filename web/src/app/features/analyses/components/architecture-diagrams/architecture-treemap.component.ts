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
import {
  hierarchy,
  HierarchyRectangularNode,
  select,
  treemap,
  treemapSquarify,
  zoom,
  ZoomBehavior,
  zoomIdentity,
  ZoomTransform,
} from 'd3';
import { IconComponent } from '../../../../components/icon/icon.component';
import {
  ArchitectureHealth,
  cohesionHealth,
  couplingHealth,
  HEALTH_COLORS,
  languageLabel,
  limitsFor,
  nearCoupling,
  typeHealth,
} from '../../models/architecture-health';
import { ArchitectureLimits, TypeMetrics } from '../../models/architecture.model';

export type TreemapSizeMetric = 'ce' | 'ca' | 'methods';
/** Colour by both limits (`health`), or by one of them. Instability is not a colour: high is fine for leaf code. */
export type TreemapColorMetric = 'health' | 'coupling' | 'cohesion';

interface TreeDatum {
  readonly name: string;
  readonly fullName?: string;
  readonly type?: TypeMetrics;
  readonly children?: TreeDatum[];
  readonly value?: number;
}

const DEFAULT_WIDTH = 860;
const DEFAULT_HEIGHT = 500;

export function treemapHealth(
  t: TypeMetrics,
  mode: TreemapColorMetric,
  limits: ArchitectureLimits,
): ArchitectureHealth {
  if (mode === 'coupling') return couplingHealth(t, limits);
  if (mode === 'cohesion') return cohesionHealth(t, limits);
  return typeHealth(t, limits);
}

/** Text on a fill: dark on amber, white on blue and red. */
const LABEL_COLORS: Readonly<Record<ArchitectureHealth, string>> = {
  within: '#ffffff',
  near: '#0b0b0b',
  over: '#ffffff',
};

function sizeValue(t: TypeMetrics, metric: TreemapSizeMetric): number {
  const values: Readonly<Record<TreemapSizeMetric, number>> = {
    ce: t.efferentCoupling,
    ca: t.afferentCoupling,
    methods: t.methodCount,
  };
  return Math.max(1, values[metric]);
}

/** The legend's text for what is over a limit in a colour mode. */
function overLabel(mode: TreemapColorMetric, limits: ArchitectureLimits): string {
  const coupling = `Ce > ${limits.maxCoupling}`;
  const cohesion = `LCOM4 > ${limits.maxLcom4}`;
  if (mode === 'coupling') return coupling;
  return mode === 'cohesion' ? cohesion : `${coupling} or ${cohesion}`;
}

/**
 * Interactive, zoomable D3 treemap of modules and their types, coloured against the project's coupling and cohesion
 * maximums (ADR 0071). Click a module to drill down into its types; use wheel/drag to pan and zoom.
 */
@Component({
  selector: 'app-architecture-treemap',
  imports: [IconComponent],
  templateUrl: './architecture-treemap.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class ArchitectureTreemapComponent {
  private readonly destroyRef = inject(DestroyRef);

  readonly types = input.required<readonly TypeMetrics[]>();
  readonly limits = input<readonly ArchitectureLimits[]>([]);
  readonly searchQuery = input('');
  readonly sizeBy = input<TreemapSizeMetric>('methods');
  readonly colorBy = input<TreemapColorMetric>('health');

  private readonly containerRef = viewChild<ElementRef<HTMLDivElement>>('treemapContainer');
  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('treemapSvg');

  protected readonly focusedModule = signal<string | null>(null);
  protected readonly hoveredType = signal<TypeMetrics | null>(null);
  protected readonly zoomPercent = signal(100);

  private width = DEFAULT_WIDTH;
  private height = DEFAULT_HEIGHT;
  private transform: ZoomTransform = zoomIdentity;
  private zoomBehavior: ZoomBehavior<SVGSVGElement, unknown> | null = null;
  private resizeObserver: ResizeObserver | null = null;
  private rafId: number | null = null;

  /** The legend: what each colour means for the colour metric and the project's limits. */
  protected readonly legend = computed(() => {
    const mode = this.colorBy();
    const languages = [...new Set(this.types().map((t) => t.language))].sort((a, b) =>
      a.localeCompare(b),
    );
    const limits = languages.map((l) => limitsFor(this.limits(), l));
    const describe = (f: (l: ArchitectureLimits) => string) => {
      const texts = limits.map(f);
      return texts.every((t) => t === texts[0])
        ? (texts[0] ?? '')
        : limits.map((l, i) => `${languageLabel(l.language)} ${texts[i]}`).join(' · ');
    };
    const entries: { health: ArchitectureHealth; label: string }[] = [
      { health: 'within', label: 'Within limits' },
    ];
    if (mode !== 'cohesion') {
      entries.push({
        health: 'near',
        label: describe((l) => `Ce ≥ ${nearCoupling(l.maxCoupling)}`),
      });
    }
    entries.push({
      health: 'over',
      label: describe((l) => overLabel(mode, l)),
    });
    return entries.map((e) => ({ ...e, color: HEALTH_COLORS[e.health] }));
  });

  protected readonly hoveredHealth = computed(() => {
    const t = this.hoveredType();
    return t ? treemapHealth(t, this.colorBy(), limitsFor(this.limits(), t.language)) : null;
  });

  protected readonly visibleTypes = computed(() => {
    const mod = this.focusedModule();
    const q = this.searchQuery().trim().toLowerCase();
    let list = this.types();
    if (mod) {
      list = list.filter((t) => t.namespace === mod);
    }
    if (q) {
      list = list.filter(
        (t) => t.name.toLowerCase().includes(q) || t.namespace.toLowerCase().includes(q),
      );
    }
    return list;
  });

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.resizeObserver?.disconnect();
      if (this.rafId !== null) cancelAnimationFrame(this.rafId);
    });

    effect((onCleanup) => {
      const container = this.containerRef()?.nativeElement;
      const svg = this.svgRef()?.nativeElement;
      if (!container || !svg) return;

      const updateSize = () => {
        const rect = container.getBoundingClientRect();
        this.width = Math.max(360, Math.floor(rect.width));
        this.height = Math.max(360, Math.floor(rect.height));
        this.scheduleRender();
      };

      updateSize();
      this.resizeObserver = new ResizeObserver(updateSize);
      this.resizeObserver.observe(container);

      const zoomBeh = zoom<SVGSVGElement, unknown>()
        .scaleExtent([1, 8])
        .on('zoom', (event) => {
          this.transform = event.transform;
          this.zoomPercent.set(Math.round(this.transform.k * 100));
          const layer = svg.querySelector('g.tm-zoom-layer');
          if (layer) {
            layer.setAttribute('transform', this.transform.toString());
          }
        });

      this.zoomBehavior = zoomBeh;
      select(svg).call(zoomBeh).on('dblclick.zoom', null);

      onCleanup(() => {
        this.resizeObserver?.disconnect();
      });
    });

    effect(() => {
      this.visibleTypes();
      this.sizeBy();
      this.colorBy();
      this.limits();
      this.focusedModule();
      untracked(() => this.scheduleRender());
    });
  }

  protected clearModuleFocus(): void {
    this.focusedModule.set(null);
    this.resetZoom();
  }

  protected resetZoom(): void {
    const svg = this.svgRef()?.nativeElement;
    if (!svg || !this.zoomBehavior) return;
    select(svg).transition().duration(200).call(this.zoomBehavior.transform, zoomIdentity);
  }

  private scheduleRender(): void {
    if (this.rafId !== null) return;
    this.rafId = requestAnimationFrame(() => {
      this.rafId = null;
      this.render();
    });
  }

  private render(): void {
    const svgEl = this.svgRef()?.nativeElement;
    if (!svgEl) return;

    const svg = select(svgEl);
    svg.attr('viewBox', `0 0 ${this.width} ${this.height}`);

    let layer = svg.select<SVGGElement>('g.tm-zoom-layer');
    if (layer.empty()) {
      layer = svg.append('g').attr('class', 'tm-zoom-layer');
    }
    layer.attr('transform', this.transform.toString());

    const list = this.visibleTypes();
    if (list.length === 0) {
      layer.selectAll('*').remove();
      return;
    }

    const focused = this.focusedModule();
    const sizeMetric = this.sizeBy();
    const colorMetric = this.colorBy();
    const allLimits = this.limits();
    const healthOf = (t: TypeMetrics) =>
      treemapHealth(t, colorMetric, limitsFor(allLimits, t.language));

    // Group types by namespace/module (cap at top 800 types if huge so treemap stays fast).
    const capped =
      list.length > 800
        ? [...list]
            .sort((a, b) => sizeValue(b, sizeMetric) - sizeValue(a, sizeMetric))
            .slice(0, 800)
        : list;

    const byModule = new Map<string, TypeMetrics[]>();
    for (const t of capped) {
      let arr = byModule.get(t.namespace);
      if (!arr) {
        arr = [];
        byModule.set(t.namespace, arr);
      }
      arr.push(t);
    }

    const rootDatum: TreeDatum = focused
      ? {
          name: focused,
          children: capped.map((t) => ({
            name: t.name,
            type: t,
            value: sizeValue(t, sizeMetric),
          })),
        }
      : {
          name: 'root',
          children: Array.from(byModule.entries()).map(([mod, items]) => ({
            name: mod.split(/[./]/).filter(Boolean).slice(-2).join('.') || mod,
            fullName: mod,
            children: items.map((t) => ({
              name: t.name,
              type: t,
              value: sizeValue(t, sizeMetric),
            })),
          })),
        };

    const root = hierarchy<TreeDatum>(rootDatum)
      .sum((d) => d.value ?? 0)
      .sort((a, b) => (b.value ?? 0) - (a.value ?? 0));

    const layoutRoot = treemap<TreeDatum>()
      .size([this.width, this.height])
      .tile(treemapSquarify)
      .paddingOuter(4)
      .paddingTop(focused ? 4 : 18)
      .paddingInner(2)(root);

    const moduleNodes = focused
      ? []
      : (layoutRoot.children ?? []).filter((d) => d.x1 - d.x0 > 2 && d.y1 - d.y0 > 2);

    const modGroups = layer
      .selectAll<SVGGElement, HierarchyRectangularNode<TreeDatum>>('g.tm-module')
      .data(moduleNodes, (d) => d.data.fullName ?? d.data.name)
      .join((enter) => {
        const g = enter.append('g').attr('class', 'tm-module');
        g.append('rect').attr('class', 'tm-module-bg');
        g.append('text').attr('class', 'tm-module-label');
        return g;
      })
      .attr('transform', (d) => `translate(${d.x0},${d.y0})`)
      .style('cursor', 'pointer')
      .on('click', (_ev, d) => {
        if (d.data.fullName) {
          this.focusedModule.set(d.data.fullName);
          this.resetZoom();
        }
      });

    modGroups
      .select<SVGRectElement>('rect.tm-module-bg')
      .attr('width', (d) => Math.max(0, d.x1 - d.x0))
      .attr('height', (d) => Math.max(0, d.y1 - d.y0))
      .attr('rx', 4)
      .attr('fill', 'var(--color-surface-muted)')
      .attr('stroke', 'var(--color-line)')
      .attr('stroke-width', 1);

    modGroups
      .select<SVGTextElement>('text.tm-module-label')
      .attr('x', 5)
      .attr('y', 13)
      .attr('fill', 'var(--color-fg-muted)')
      .attr('font-size', '10px')
      .attr('font-weight', '600')
      .text((d) => {
        const w = d.x1 - d.x0;
        if (w < 44) return '';
        const maxChars = Math.floor((w - 10) / 6);
        const label = d.data.name;
        return label.length > maxChars ? `${label.slice(0, Math.max(1, maxChars - 1))}…` : label;
      });

    const leaves = layoutRoot.leaves().filter((d) => d.x1 - d.x0 > 1.5 && d.y1 - d.y0 > 1.5);

    const leafGroups = layer
      .selectAll<SVGGElement, HierarchyRectangularNode<TreeDatum>>('g.tm-leaf')
      .data(leaves, (d) => `${d.data.type?.namespace}::${d.data.type?.name}`)
      .join((enter) => {
        const g = enter.append('g').attr('class', 'tm-leaf');
        g.append('rect').attr('class', 'tm-leaf-rect');
        g.append('text').attr('class', 'tm-leaf-label');
        return g;
      })
      .attr('transform', (d) => `translate(${d.x0},${d.y0})`)
      .style('cursor', 'pointer')
      .on('mouseenter', (_ev, d) => this.hoveredType.set(d.data.type ?? null))
      .on('mouseleave', () => this.hoveredType.set(null))
      .on('click', (_ev, d) => {
        if (!focused && d.data.type) {
          this.focusedModule.set(d.data.type.namespace);
          this.resetZoom();
        }
      });

    leafGroups
      .select<SVGRectElement>('rect.tm-leaf-rect')
      .attr('width', (d) => Math.max(0, d.x1 - d.x0))
      .attr('height', (d) => Math.max(0, d.y1 - d.y0))
      .attr('rx', 2)
      .attr('fill', (d) =>
        d.data.type ? HEALTH_COLORS[healthOf(d.data.type)] : 'var(--color-line)',
      )
      .attr('fill-opacity', 0.9)
      // Over a limit: an outline in the text colour, so it does not rest on colour alone.
      .attr('stroke', (d) =>
        d.data.type && healthOf(d.data.type) === 'over'
          ? 'var(--color-fg)'
          : 'var(--color-surface)',
      )
      .attr('stroke-width', (d) => (d.data.type && healthOf(d.data.type) === 'over' ? 1.5 : 1));

    leafGroups
      .select<SVGTextElement>('text.tm-leaf-label')
      .attr('x', 4)
      .attr('y', 13)
      .attr('fill', (d) => (d.data.type ? LABEL_COLORS[healthOf(d.data.type)] : '#ffffff'))
      .attr('font-size', '10px')
      .attr('font-weight', '500')
      .style('pointer-events', 'none')
      .text((d) => {
        const w = d.x1 - d.x0;
        const h = d.y1 - d.y0;
        if (w < 36 || h < 18) return '';
        const maxChars = Math.floor((w - 8) / 6);
        const label = d.data.name;
        return label.length > maxChars ? `${label.slice(0, Math.max(1, maxChars - 1))}…` : label;
      });
  }
}
