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
import {
  cycleMembership,
  DISTANCE_FAR,
  DISTANCE_NEAR,
  isIsolated,
  languageColor,
  languageLabel,
  shortModuleName,
} from '../../models/architecture-health';
import { DependencyCycle, ModuleMetrics } from '../../models/architecture.model';

const MARGIN = { top: 24, right: 28, bottom: 44, left: 52 };
const DEFAULT_WIDTH = 860;
const DEFAULT_HEIGHT = 480;
/** How many of the modules furthest from the main sequence get a label (those whose label fits). */
const LABELLED_OUTLIERS = 8;
/** An estimate of a label character's width at 11px, to keep labels from overlapping. */
const LABEL_CHAR_WIDTH = 6.2;

const moduleId = (m: ModuleMetrics) => `${m.language}:${m.name}`;

function verdictOf(m: ModuleMetrics): string {
  if (m.distance >= DISTANCE_FAR) return 'Far from the main sequence';
  return m.distance >= DISTANCE_NEAR
    ? 'Drifting from the main sequence'
    : 'Close to the main sequence';
}

/** The corner a module away from the main sequence drifts to; null when it is close. */
function zoneOf(m: ModuleMetrics): string | null {
  if (m.distance < DISTANCE_NEAR) return null;
  return m.abstractness + m.instability < 1
    ? 'Toward the zone of pain: concrete and depended on, so hard to change.'
    : 'Toward the zone of uselessness: abstract, and little depends on it.';
}

/**
 * D3 instability (I) against abstractness (A) of the modules, with the main sequence (`A + I = 1`), the zone of pain
 * (bottom left) and the zone of uselessness (top right), and `d3.zoom()` axis rescaling (ADR 0068, 0071).
 *
 * Position already shows the distance from the main sequence, so colour shows the language. The modules furthest from
 * the line are labelled; modules in a dependency cycle have a dashed ring. Modules with no coupling either way are not
 * plotted: their instability is 0 by definition, which would put them in the zone of pain for nothing.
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
  readonly cycles = input<readonly DependencyCycle[]>([]);
  readonly searchQuery = input('');
  /** The selected module's name, kept in the query string by the page. */
  readonly selectedId = input<string | null>(null);

  readonly selectedIdChange = output<string | null>();
  /** Asks to show a module in the dependency graph. */
  readonly showInGraph = output<string>();

  private readonly containerRef = viewChild<ElementRef<HTMLDivElement>>('chartContainer');
  private readonly svgRef = viewChild<ElementRef<SVGSVGElement>>('chartSvg');

  protected readonly hoveredModule = signal<ModuleMetrics | null>(null);
  protected readonly zoomPercent = signal(100);

  /** The modules on the chart: those with some coupling. */
  protected readonly plotted = computed(() => this.modules().filter((m) => !isIsolated(m)));
  protected readonly isolatedCount = computed(() => this.modules().length - this.plotted().length);
  protected readonly languages = computed(() =>
    [...new Set(this.plotted().map((m) => m.language))]
      .sort((a, b) => a.localeCompare(b))
      .map((language) => ({
        language,
        label: languageLabel(language),
        color: languageColor(language),
      })),
  );
  private readonly membership = computed(() => cycleMembership(this.cycles()));
  /** The modules drifting from the main sequence: the furthest that fit get a label. */
  private readonly outliers = computed(
    () =>
      new Set(
        this.plotted()
          .filter((m) => m.distance >= DISTANCE_NEAR)
          .map(moduleId),
      ),
  );

  protected readonly selectedModule = computed(() => {
    const id = this.selectedId();
    return id ? (this.plotted().find((m) => m.name === id) ?? null) : null;
  });

  private width = DEFAULT_WIDTH;
  private height = DEFAULT_HEIGHT;
  private transform: ZoomTransform = zoomIdentity;
  private zoomBehavior: ZoomBehavior<SVGSVGElement, unknown> | null = null;
  private resizeObserver: ResizeObserver | null = null;
  private rafId: number | null = null;

  protected readonly activeModule = computed(() => this.hoveredModule() ?? this.selectedModule());

  protected readonly activeDetails = computed(() => {
    const m = this.activeModule();
    if (!m) return null;
    return {
      module: m,
      language: languageLabel(m.language),
      cycle: this.membership().get(`${m.language}:${m.name}`),
      verdict: verdictOf(m),
      zone: zoneOf(m),
    };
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
      this.plotted();
      this.cycles();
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
      plot.append('g').attr('class', 'ms-rings');
      plot.append('g').attr('class', 'ms-bubbles');
      plot.append('g').attr('class', 'ms-labels');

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
    const isSel = (d: ModuleMetrics) => sel?.name === d.name && sel?.language === d.language;
    const isHov = (d: ModuleMetrics) => hov?.name === d.name && hov?.language === d.language;
    const isMatch = (d: ModuleMetrics) => query.length > 0 && d.name.toLowerCase().includes(query);
    const radius = (d: ModuleMetrics) =>
      Math.max(5, Math.min(22, 4 + Math.sqrt(d.typeCount) * 2.2));
    const membership = this.membership();
    const inCycle = (d: ModuleMetrics) => membership.has(moduleId(d));

    const mods = this.plotted();

    // Dashed rings around modules in a dependency cycle.
    root
      .select('g.ms-rings')
      .selectAll<SVGCircleElement, ModuleMetrics>('circle.ms-ring')
      .data(mods.filter(inCycle), moduleId)
      .join('circle')
      .attr('class', 'ms-ring')
      .attr('cx', (d) => x(d.instability))
      .attr('cy', (d) => y(d.abstractness))
      .attr('r', (d) => radius(d) + 4)
      .attr('fill', 'none')
      .attr('stroke', 'var(--color-chart-over)')
      .attr('stroke-width', 1.5)
      .attr('stroke-dasharray', '3 2.5')
      .attr('opacity', (d) => (query && !isMatch(d) ? 0.25 : 1))
      .style('pointer-events', 'none');

    root
      .select('g.ms-bubbles')
      .selectAll<SVGCircleElement, ModuleMetrics>('circle.ms-bubble')
      .data(mods, moduleId)
      .join('circle')
      .attr('class', 'ms-bubble')
      .attr('cx', (d) => x(d.instability))
      .attr('cy', (d) => y(d.abstractness))
      .attr('r', radius)
      .attr('fill', (d) => languageColor(d.language))
      .attr('fill-opacity', (d) => {
        if (isSel(d)) return 0.95;
        if (query && !isMatch(d)) return 0.15;
        return 0.72;
      })
      .attr('stroke', (d) =>
        isSel(d) || isHov(d) ? 'var(--color-primary)' : 'var(--color-surface)',
      )
      .attr('stroke-width', (d) => (isSel(d) || isHov(d) ? 2.5 : 2))
      .style('cursor', 'pointer')
      .on('mouseenter', (_ev, d) => this.hoveredModule.set(d))
      .on('mouseleave', () => this.hoveredModule.set(null))
      .on('click', (_ev, d) => this.selectedIdChange.emit(isSel(d) ? null : d.name));

    // Direct labels: the selection, search matches and outliers, in that order; a label that would overlap one already
    // placed (or leave the plot) is dropped, so piles of modules at the same point do not turn into a smudge.
    const outliers = this.outliers();
    const priority = (d: ModuleMetrics) => {
      if (isSel(d)) return 0;
      return isMatch(d) ? 1 : 2;
    };
    const candidates = mods
      .filter((d) => outliers.has(moduleId(d)) || isSel(d) || isMatch(d))
      .sort((a, b) => priority(a) - priority(b) || b.distance - a.distance);
    const placed: { x0: number; y0: number; x1: number; y1: number }[] = [];
    const labels: { module: ModuleMetrics; text: string; x: number; y: number }[] = [];
    let outlierLabels = 0;
    for (const d of candidates) {
      const isOutlierOnly = priority(d) === 2;
      if (isOutlierOnly && outlierLabels >= LABELLED_OUTLIERS) break;
      const text = shortModuleName(d.name, 2);
      const width = text.length * LABEL_CHAR_WIDTH;
      const cx = x(d.instability);
      const cy = y(d.abstractness);
      // Right of the bubble, unless that leaves the plot.
      const right = cx + radius(d) + 4;
      const lx = right + width <= innerW ? right : cx - radius(d) - 4 - width;
      const box = { x0: lx - 2, y0: cy - 8, x1: lx + width + 2, y1: cy + 6 };
      const inside = box.x0 >= 0 && box.x1 <= innerW && box.y0 >= 0 && box.y1 <= innerH;
      const overlaps = placed.some(
        (p) => box.x0 < p.x1 && box.x1 > p.x0 && box.y0 < p.y1 && box.y1 > p.y0,
      );
      if (!isSel(d) && (!inside || overlaps)) continue;
      placed.push(box);
      labels.push({ module: d, text, x: lx, y: cy + 4 });
      if (isOutlierOnly) outlierLabels++;
    }
    root
      .select('g.ms-labels')
      .selectAll<SVGTextElement, (typeof labels)[number]>('text.ms-label')
      .data(labels, (l) => moduleId(l.module))
      .join('text')
      .attr('class', 'ms-label')
      .attr('x', (l) => l.x)
      .attr('y', (l) => l.y)
      .attr('fill', 'var(--color-fg)')
      .attr('font-size', '11px')
      .attr('font-weight', (l) => (isSel(l.module) ? '600' : '400'))
      .attr('paint-order', 'stroke')
      .attr('stroke', 'var(--color-surface)')
      .attr('stroke-width', 3)
      .style('pointer-events', 'none')
      .text((l) => l.text);
  }
}
