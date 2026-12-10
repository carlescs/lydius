import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { LineDatum } from '../../../models/chart.model';
import { compactNumber, hostWidth, keyboardIndex, niceRange, niceTicks } from '../chart-scale';

const MARGIN = { top: 12, bottom: 24 } as const;

/**
 * One series over an ordered axis (days): a 2px line over a light wash, the latest value labelled
 * at its end, a crosshair tooltip on hover and with the arrow keys, and a table view. A point with
 * a link opens it when clicked.
 */
@Component({
  selector: 'app-line-chart',
  templateUrl: './line-chart.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
})
export class LineChartComponent {
  private readonly router = inject(Router);

  readonly data = input.required<readonly LineDatum[]>();
  /** Accessible name of the chart; also the table's caption. */
  readonly label = input.required<string>();
  /** What a value counts, for the tooltip and the table: "open issues". */
  readonly valueLabel = input.required<string>();
  /** Heading of the table's first column. */
  readonly categoryLabel = input('');
  readonly height = input(200);
  /** The axis reaches at least this value, e.g. 100 for percentages. */
  readonly max = input(0);
  /**
   * How values read on the axis, the end label, the tooltip and the table, e.g. `85.2%`. By default
   * the axis and the end label are compact (12.9K) and the tooltip and table exact.
   */
  readonly format = input<((value: number) => string) | undefined>(undefined);

  /** Exact values: the tooltip, the table and the summary. */
  protected readonly formatValue = computed(() => this.format() ?? String);

  /**
   * Starts with the axis zoomed to the data; clicking the axis switches between that and the full
   * axis from 0 (to `max`). Without it the axis always starts at 0.
   */
  readonly zoomable = input(false);

  /** Whether a zoomable chart shows the data's range rather than the full axis. */
  readonly zoomed = signal(true);

  protected readonly width = hostWidth(640);
  protected readonly active = signal<number | undefined>(undefined);

  protected readonly layout = computed(() => {
    const data = this.data();
    const width = this.width();
    const height = this.height();
    const format = this.format() ?? compactNumber;
    const values = data.map((d) => d.value);
    const zoomed = this.zoomable() && this.zoomed() && values.length > 0;
    const max = this.max();
    const ticks = zoomed
      ? niceRange(Math.min(...values), Math.max(...values)).filter(
          (t) => t >= 0 && (max <= 0 || t <= max),
        )
      : niceTicks(Math.max(max, ...values));
    const floor = ticks[0];
    const top = ticks[ticks.length - 1];
    const last = data.length > 0 ? format(data[data.length - 1].value) : '';
    const left = 12 + 7 * Math.max(...ticks.map((t) => format(t).length));
    // Room on the right for the label at the end of the line.
    const right = width - 12 - 7 * last.length;
    const bottom = height - MARGIN.bottom;
    const step = data.length > 1 ? (right - left) / (data.length - 1) : 0;
    const x = (i: number) => (data.length > 1 ? left + step * i : (left + right) / 2);
    const y = (value: number) =>
      bottom - ((value - floor) / (top - floor || 1)) * (bottom - MARGIN.top);
    const points = data.map((d, i) => ({ datum: d, x: x(i), y: y(d.value) }));
    const line = points.map((p, i) => `${i === 0 ? 'M' : 'L'}${p.x},${p.y}`).join('');
    const area =
      points.length > 0
        ? `${line}L${points[points.length - 1].x},${bottom}L${points[0].x},${bottom}Z`
        : '';
    const every = Math.ceil(data.length / Math.max(2, Math.floor((right - left) / 72)));
    return {
      left,
      right,
      zoomed,
      top: MARGIN.top,
      bottom,
      step,
      ticks: ticks.map((value) => ({ value, text: format(value), y: y(value) })),
      points,
      labels: points.filter((_, i) => (data.length - 1 - i) % every === 0),
      line,
      area,
      end: points[points.length - 1],
      endLabel: last,
    };
  });

  protected readonly tooltip = computed(() => {
    const index = this.active();
    const point = index === undefined ? undefined : this.layout().points[index];
    if (!point) return undefined;
    return { point, x: Math.min(Math.max(point.x, 80), this.width() - 80) };
  });

  protected readonly summary = computed(() => {
    const data = this.data();
    if (data.length === 0) return `${this.label()}: no data.`;
    const lastPoint = data[data.length - 1];
    const format = this.formatValue();
    return `${this.label()}: ${format(lastPoint.value)} ${this.valueLabel()} on ${lastPoint.title}, ${format(data[0].value)} on ${data[0].title}. The table below lists every value.`;
  });

  protected onPointerMove(event: PointerEvent, svg: Element): void {
    const { left, step, points } = this.layout();
    if (points.length === 0) return;
    const x = event.clientX - svg.getBoundingClientRect().left;
    const index = step > 0 ? Math.round((x - left) / step) : 0;
    this.active.set(Math.min(points.length - 1, Math.max(0, index)));
  }

  protected onKeydown(event: KeyboardEvent): void {
    const next = keyboardIndex(event.key, this.active(), this.data().length);
    if (next !== undefined) {
      event.preventDefault();
      this.active.set(next);
    } else if (event.key === 'Enter') {
      this.open(this.active());
    }
  }

  protected toggleZoom(): void {
    this.zoomed.update((zoomed) => !zoomed);
  }

  protected open(index: number | undefined): void {
    const link = index === undefined ? undefined : this.data()[index]?.link;
    if (link) void this.router.navigate(link);
  }
}
