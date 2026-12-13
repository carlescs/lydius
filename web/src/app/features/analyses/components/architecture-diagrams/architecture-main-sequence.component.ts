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
  axisBottom,
  axisLeft,
  scaleLinear,
  select,
  zoom,
  ZoomBehavior,
  zoomIdentity,
  ZoomTransform,
} from 'd3';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ModuleMetrics } from '../../models/architecture.model';

const MARGIN = { top: 24, right: 28, bottom: 44, left: 52 };
const DEFAULT_WIDTH = 860;
const DEFAULT_HEIGHT = 480;

function distanceColor(d: number): string {
  if (d >= 0.6) return 'var(--color-severity-critical)';
  if (d >= 0.35) return 'var(--color-severity-high)';
  return 'var(--color-success)';
}

/**
 * D3 Instability (I) vs Abstractness (A) Main Sequence scatter/bubble chart.
 * Shows the ideal Main Sequence (`A + I = 1`), Zone of Pain (bottom-left), and
 * Zone of Uselessness (top-right), with smooth `d3.zoom()` axis rescaling.
 */
@Component({
  selector: 'app-architecture-main-sequence',
  imports: [IconComponent],
  templateUrl: './architecture-main-sequence.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class ArchitectureMainSequenceComponent {
  private readonly destroyRef = inject(DestroyRef);

  readonly modules = input.required<readonly ModuleMetrics[]>();
  readonly searchQuery = input('');

  private readonly containerRef = viewChild<ElementRef<HTMLDivElement>>('chartContainer');
  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('chartSvg');

  protected readonly hoveredModule = signal<ModuleMetrics | null>(null);
  protected readonly selectedModule = signal<ModuleMetrics | null>(null);
  protected readonly zoomPercent = signal(100);

  private width = DEFAULT_WIDTH;
  private height = DEFAULT_HEIGHT;
  private transform: ZoomTransform = zoomIdentity;
  private zoomBehavior: ZoomBehavior<SVGSVGElement, unknown> | null = null;
  private resizeObserver: ResizeObserver | null = null;
  private rafId: number | null = null;

  protected readonly activeModule = computed(() => this.hoveredModule() ?? this.selectedModule());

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
        this.height = Math.max(340, Math.floor(rect.height));
        this.scheduleRender();
      };

      updateSize();
      this.resizeObserver = new ResizeObserver(updateSize);
      this.resizeObserver.observe(container);

      const zoomBeh = zoom<SVGSVGElement, unknown>()
        .scaleExtent([0.8, 12])
        .on('zoom', (event) => {
          this.transform = event.transform;
          this.zoomPercent.set(Math.round(this.transform.k * 100));
          this.scheduleRender();
        });

      this.zoomBehavior = zoomBeh;
      select(svg).call(zoomBeh).on('dblclick.zoom', null);

      onCleanup(() => {
        this.resizeObserver?.disconnect();
      });
    });

    effect(() => {
      this.modules();
      this.searchQuery();
      this.selectedModule();
      this.hoveredModule();
      untracked(() => this.scheduleRender());
    });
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

    const innerW = Math.max(100, this.width - MARGIN.left - MARGIN.right);
    const innerH = Math.max(100, this.height - MARGIN.top - MARGIN.bottom);

    const baseX = scaleLinear().domain([-0.05, 1.05]).range([0, innerW]);
    const baseY = scaleLinear().domain([-0.05, 1.05]).range([innerH, 0]);
    const x = this.transform.rescaleX(baseX);
    const y = this.transform.rescaleY(baseY);

    let root = svg.select<SVGGElement>('g.ms-root');
    if (root.empty()) {
      const defs = svg.append('defs');
      defs
        .append('clipPath')
        .attr('id', 'ms-plot-clip')
        .append('rect')
        .attr('class', 'ms-clip-rect');

      root = svg.append('g').attr('class', 'ms-root');
      const plot = root
        .append('g')
        .attr('class', 'ms-plot')
        .attr('clip-path', 'url(#ms-plot-clip)');

      plot.append('path').attr('class', 'ms-zone-pain');
      plot.append('path').attr('class', 'ms-zone-useless');
      plot.append('line').attr('class', 'ms-main-seq');
      plot.append('text').attr('class', 'ms-label-pain');
      plot.append('text').attr('class', 'ms-label-useless');
      plot.append('g').attr('class', 'ms-bubbles');

      root.append('g').attr('class', 'ms-axis-x');
      root.append('g').attr('class', 'ms-axis-y');
      root.append('text').attr('class', 'ms-title-x');
      root.append('text').attr('class', 'ms-title-y');
    }

    svg.select('rect.ms-clip-rect').attr('width', innerW).attr('height', innerH);
    root.attr('transform', `translate(${MARGIN.left},${MARGIN.top})`);

    // Axes
    root
      .select<SVGGElement>('g.ms-axis-x')
      .attr('transform', `translate(0,${innerH})`)
      .call(axisBottom(x).ticks(6))
      .call((g) =>
        g.selectAll('text').attr('fill', 'var(--color-fg-muted)').attr('font-size', '11px'),
      )
      .call((g) => g.selectAll('path, line').attr('stroke', 'var(--color-line)'));

    root
      .select<SVGGElement>('g.ms-axis-y')
      .call(axisLeft(y).ticks(6))
      .call((g) =>
        g.selectAll('text').attr('fill', 'var(--color-fg-muted)').attr('font-size', '11px'),
      )
      .call((g) => g.selectAll('path, line').attr('stroke', 'var(--color-line)'));

    root
      .select('text.ms-title-x')
      .attr('x', innerW / 2)
      .attr('y', innerH + 36)
      .attr('text-anchor', 'middle')
      .attr('fill', 'var(--color-fg-muted)')
      .attr('font-size', '12px')
      .text('Instability (I = Ce / (Ca + Ce))');

    root
      .select('text.ms-title-y')
      .attr('transform', 'rotate(-90)')
      .attr('x', -innerH / 2)
      .attr('y', -38)
      .attr('text-anchor', 'middle')
      .attr('fill', 'var(--color-fg-muted)')
      .attr('font-size', '12px')
      .text('Abstractness (A = Abstract / Types)');

    // Zone of Pain: triangle (0,0) - (0.4,0) - (0,0.4)
    root
      .select('path.ms-zone-pain')
      .attr('d', `M ${x(0)} ${y(0)} L ${x(0.45)} ${y(0)} L ${x(0)} ${y(0.45)} Z`)
      .attr('fill', 'var(--color-severity-critical)')
      .attr('fill-opacity', '0.07');

    // Zone of Uselessness: triangle (1,1) - (0.55,1) - (1,0.55)
    root
      .select('path.ms-zone-useless')
      .attr('d', `M ${x(1)} ${y(1)} L ${x(0.55)} ${y(1)} L ${x(1)} ${y(0.55)} Z`)
      .attr('fill', 'var(--color-severity-high)')
      .attr('fill-opacity', '0.07');

    root
      .select('text.ms-label-pain')
      .attr('x', x(0.03))
      .attr('y', y(0.04))
      .attr('fill', 'var(--color-fg-muted)')
      .attr('font-size', '11px')
      .text('Zone of Pain');

    root
      .select('text.ms-label-useless')
      .attr('x', x(0.97))
      .attr('y', y(0.96))
      .attr('text-anchor', 'end')
      .attr('fill', 'var(--color-fg-muted)')
      .attr('font-size', '11px')
      .text('Zone of Uselessness');

    // Main sequence line: A + I = 1
    root
      .select('line.ms-main-seq')
      .attr('x1', x(0))
      .attr('y1', y(1))
      .attr('x2', x(1))
      .attr('y2', y(0))
      .attr('stroke', 'var(--color-primary)')
      .attr('stroke-width', 1.5)
      .attr('stroke-dasharray', '5 4')
      .attr('stroke-opacity', 0.7);

    const query = this.searchQuery().trim().toLowerCase();
    const sel = this.selectedModule();
    const hov = this.hoveredModule();

    const mods = this.modules();
    root
      .select('g.ms-bubbles')
      .selectAll<SVGCircleElement, ModuleMetrics>('circle.ms-bubble')
      .data(mods, (d) => `${d.language}:${d.name}`)
      .join('circle')
      .attr('class', 'ms-bubble')
      .attr('cx', (d) => x(d.instability))
      .attr('cy', (d) => y(d.abstractness))
      .attr('r', (d) => Math.max(5, Math.min(22, 4 + Math.sqrt(d.typeCount) * 2.2)))
      .attr('fill', (d) => distanceColor(d.distance))
      .attr('fill-opacity', (d) => {
        if (sel && sel.name === d.name && sel.language === d.language) return 0.95;
        if (query && !d.name.toLowerCase().includes(query)) return 0.15;
        return 0.72;
      })
      .attr('stroke', (d) => {
        const isSel = sel?.name === d.name && sel?.language === d.language;
        const isHov = hov?.name === d.name && hov?.language === d.language;
        return isSel || isHov ? 'var(--color-primary)' : 'var(--color-surface)';
      })
      .attr('stroke-width', (d) => {
        const isSel = sel?.name === d.name && sel?.language === d.language;
        const isHov = hov?.name === d.name && hov?.language === d.language;
        return isSel || isHov ? 2.5 : 1.25;
      })
      .style('cursor', 'pointer')
      .on('mouseenter', (_ev, d) => this.hoveredModule.set(d))
      .on('mouseleave', () => this.hoveredModule.set(null))
      .on('click', (_ev, d) => {
        const cur = this.selectedModule();
        this.selectedModule.set(cur?.name === d.name && cur?.language === d.language ? null : d);
      });
  }
}
