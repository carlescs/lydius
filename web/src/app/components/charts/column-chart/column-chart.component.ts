import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ChartSeries, ColumnDatum } from '../../../models/chart.model';
import { columnPath, compactNumber, hostWidth, niceTicks } from '../chart-scale';

const MARGIN = { top: 8, right: 8, bottom: 24 } as const;
/** Widest a column gets: the band's leftover is air. */
const MAX_COLUMN = 24;
/** Surface gap between stacked segments. */
const GAP = 2;

interface Segment {
  readonly key: string;
  readonly fill: string;
  readonly path: string;
}

interface Column {
  readonly datum: ColumnDatum;
  readonly total: number;
  /** Centre of the column. */
  readonly cx: number;
  readonly segments: readonly Segment[];
  /** Shown under the axis: not every column gets a label when they are many. */
  readonly showLabel: boolean;
}

/**
 * Stacked columns over a category axis (days, analyses), with a legend, a hover and keyboard
 * tooltip and a table view. Series stack bottom to top in the order given; a column with a link
 * opens it when clicked.
 */
@Component({
  selector: 'app-column-chart',
  templateUrl: './column-chart.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
})
export class ColumnChartComponent {
  private readonly router = inject(Router);

  readonly series = input.required<readonly ChartSeries[]>();
  readonly data = input.required<readonly ColumnDatum[]>();
  /** Accessible name of the chart; also the table's caption. */
  readonly label = input.required<string>();
  /** Height of the plot, axis labels included, in pixels. */
  readonly height = input(200);
  /** Heading of the table's first column. */
  readonly categoryLabel = input('');

  protected readonly width = hostWidth(640);
  protected readonly active = signal<number | undefined>(undefined);
  protected readonly format = compactNumber;

  protected readonly layout = computed(() => {
    const series = this.series();
    const data = this.data();
    const width = this.width();
    const height = this.height();

    const totals = data.map((d) => series.reduce((sum, s) => sum + (d.values[s.key] ?? 0), 0));
    const ticks = niceTicks(Math.max(0, ...totals));
    const top = ticks[ticks.length - 1];
    const left = 12 + 7 * Math.max(...ticks.map((t) => compactNumber(t).length));
    const plotWidth = Math.max(1, width - left - MARGIN.right);
    const bottom = height - MARGIN.bottom;
    const plotHeight = bottom - MARGIN.top;
    const band = plotWidth / Math.max(1, data.length);
    const columnWidth = Math.max(2, Math.min(MAX_COLUMN, band * 0.6));
    const every = Math.ceil(data.length / Math.max(2, Math.floor(plotWidth / 64)));
    const y = (value: number) => bottom - (value / top) * plotHeight;

    const columns: Column[] = data.map((datum, i) => {
      const cx = left + band * (i + 0.5);
      const x = cx - columnWidth / 2;
      const drawn = series.filter((s) => (datum.values[s.key] ?? 0) > 0);
      let base = bottom;
      const segments = drawn.map((s, index): Segment => {
        const h = ((datum.values[s.key] ?? 0) / top) * plotHeight;
        const segmentTop = base - h;
        // Every segment but the first leaves a gap below it; the top one gets rounded corners.
        const foot = index === 0 ? base : base - GAP;
        const visible = Math.max(1, foot - segmentTop);
        const path =
          index === drawn.length - 1
            ? columnPath(x, foot - visible, columnWidth, visible)
            : `M${x},${foot}V${foot - visible}H${x + columnWidth}V${foot}Z`;
        base = segmentTop;
        return { key: s.key, fill: s.fill, path };
      });
      return {
        datum,
        total: totals[i],
        cx,
        segments,
        showLabel: (data.length - 1 - i) % every === 0,
      };
    });

    return {
      left,
      right: width - MARGIN.right,
      top: MARGIN.top,
      bottom,
      band,
      ticks: ticks.map((value) => ({ value, y: y(value) })),
      columns,
    };
  });

  /** The active column with its tooltip position, clamped inside the chart. */
  protected readonly tooltip = computed(() => {
    const index = this.active();
    const column = index === undefined ? undefined : this.layout().columns[index];
    if (!column) return undefined;
    const x = Math.min(Math.max(column.cx, 88), this.width() - 88);
    return { column, x };
  });

  protected readonly summary = computed(() => {
    const data = this.data();
    if (data.length === 0) return `${this.label()}: no data.`;
    return `${this.label()}: ${data.length} columns, from ${data[0].title} to ${data[data.length - 1].title}. The table below lists every value.`;
  });

  protected onPointerMove(event: PointerEvent, svg: Element): void {
    const { left, band, columns } = this.layout();
    const x = event.clientX - svg.getBoundingClientRect().left;
    const index = Math.floor((x - left) / band);
    this.active.set(index >= 0 && index < columns.length ? index : undefined);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const count = this.data().length;
    if (count === 0) return;
    const current = this.active();
    const moves: Record<string, number> = {
      ArrowLeft: (current ?? count) - 1,
      ArrowRight: (current ?? -1) + 1,
      Home: 0,
      End: count - 1,
    };
    if (event.key in moves) {
      event.preventDefault();
      this.active.set(Math.min(count - 1, Math.max(0, moves[event.key])));
    } else if (event.key === 'Enter' && current !== undefined) {
      this.open(current);
    }
  }

  protected open(index: number | undefined): void {
    const link = index === undefined ? undefined : this.data()[index]?.link;
    if (link) void this.router.navigate(link);
  }
}
