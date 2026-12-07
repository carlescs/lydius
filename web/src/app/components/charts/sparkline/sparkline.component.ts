import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

const PAD_X = 4;
const PAD_Y = 4;

/**
 * A compact trend line for table rows: a 2px line over a light wash with an endpoint dot,
 * matching `LineChartComponent` without axes or chrome.
 */
@Component({
  selector: 'app-sparkline',
  templateUrl: './sparkline.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-block align-middle leading-none' },
})
export class SparklineComponent {
  readonly values = input.required<readonly number[]>();
  /** Accessible name describing the series. */
  readonly label = input.required<string>();
  readonly width = input(88);
  readonly height = input(24);

  protected readonly layout = computed(() => {
    const values = this.values();
    const width = this.width();
    const height = this.height();
    const left = PAD_X;
    const right = width - PAD_X;
    const top = PAD_Y;
    const bottom = height - PAD_Y;

    if (values.length === 0) {
      return { points: [], line: '', area: '', end: undefined };
    }

    if (values.length === 1) {
      const point = { x: (left + right) / 2, y: (top + bottom) / 2 };
      return { points: [point], line: '', area: '', end: point };
    }

    const min = Math.min(...values);
    const max = Math.max(...values);
    const span = max - min;
    const step = (right - left) / (values.length - 1);
    const y = (value: number) =>
      span === 0 ? (top + bottom) / 2 : bottom - ((value - min) / span) * (bottom - top);

    const points = values.map((v, i) => ({ x: left + step * i, y: y(v) }));
    const line = points.map((p, i) => `${i === 0 ? 'M' : 'L'}${p.x},${p.y}`).join('');
    const area = `${line}L${points[points.length - 1].x},${bottom}L${points[0].x},${bottom}Z`;
    return { points, line, area, end: points[points.length - 1] };
  });
}
