import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { LineDatum } from '../../../models/chart.model';
import { compactNumber, hostWidth, niceTicks } from '../chart-scale';

const MARGIN = { top: 12, bottom: 24 } as const;

/**
 * One series over an ordered axis (days): a 2px line over a light wash, the latest value labelled
 * at its end, a crosshair tooltip on hover and with the arrow keys, and a table view.
 */
@Component({
  selector: 'app-line-chart',
  templateUrl: './line-chart.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
})
export class LineChartComponent {
  readonly data = input.required<readonly LineDatum[]>();
  /** Accessible name of the chart; also the table's caption. */
  readonly label = input.required<string>();
  /** What a value counts, for the tooltip and the table: "open issues". */
  readonly valueLabel = input.required<string>();
  /** Heading of the table's first column. */
  readonly categoryLabel = input('');
  readonly height = input(200);

  protected readonly width = hostWidth(640);
  protected readonly active = signal<number | undefined>(undefined);
  protected readonly format = compactNumber;

  protected readonly layout = computed(() => {
    const data = this.data();
    const width = this.width();
    const height = this.height();
    const ticks = niceTicks(Math.max(0, ...data.map((d) => d.value)));
    const top = ticks[ticks.length - 1];
    const last = data.length > 0 ? compactNumber(data[data.length - 1].value) : '';
    const left = 12 + 7 * Math.max(...ticks.map((t) => compactNumber(t).length));
    // Room on the right for the label at the end of the line.
    const right = width - 12 - 7 * last.length;
    const bottom = height - MARGIN.bottom;
    const step = data.length > 1 ? (right - left) / (data.length - 1) : 0;
    const x = (i: number) => (data.length > 1 ? left + step * i : (left + right) / 2);
    const y = (value: number) => bottom - (value / top) * (bottom - MARGIN.top);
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
      top: MARGIN.top,
      bottom,
      step,
      ticks: ticks.map((value) => ({ value, y: y(value) })),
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
    return `${this.label()}: ${lastPoint.value} ${this.valueLabel()} on ${lastPoint.title}, ${data[0].value} on ${data[0].title}. The table below lists every value.`;
  });

  protected onPointerMove(event: PointerEvent, svg: Element): void {
    const { left, step, points } = this.layout();
    if (points.length === 0) return;
    const x = event.clientX - svg.getBoundingClientRect().left;
    const index = step > 0 ? Math.round((x - left) / step) : 0;
    this.active.set(Math.min(points.length - 1, Math.max(0, index)));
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
    }
  }
}
