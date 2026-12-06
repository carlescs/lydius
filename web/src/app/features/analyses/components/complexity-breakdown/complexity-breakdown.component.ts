import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  model,
  output,
  signal,
} from '@angular/core';
import {
  compactNumber,
  hostWidth,
  keyboardIndex,
  niceTicks,
} from '../../../../components/charts/chart-scale';
import { ComplexityBreakdown, ComplexityPoint } from '../../models/finding.model';

interface PaletteEntry {
  readonly fill: string;
  readonly swatch: string;
  readonly stroke: string;
}

const PALETTE: readonly PaletteEntry[] = [
  { fill: 'fill-primary', swatch: 'bg-primary', stroke: 'stroke-primary' },
  { fill: 'fill-severity-high', swatch: 'bg-severity-high', stroke: 'stroke-severity-high' },
  { fill: 'fill-severity-medium', swatch: 'bg-severity-medium', stroke: 'stroke-severity-medium' },
  { fill: 'fill-severity-low', swatch: 'bg-severity-low', stroke: 'stroke-severity-low' },
  { fill: 'fill-success', swatch: 'bg-success', stroke: 'stroke-success' },
  {
    fill: 'fill-severity-critical',
    swatch: 'bg-severity-critical',
    stroke: 'stroke-severity-critical',
  },
];

export interface ConstructGroup {
  readonly kind: string;
  readonly count: number;
  readonly fill: string;
  readonly swatch: string;
  readonly stroke: string;
}

interface BarSegment {
  readonly key: string;
  readonly label: string;
  readonly count: number;
  readonly x: number;
  readonly width: number;
  readonly fill: string;
}

interface ComplexityStep {
  readonly index: number;
  readonly point: ComplexityPoint;
  readonly running: number;
  readonly overLimit: boolean;
}

interface ChartStop {
  readonly key: string;
  readonly line: number | null;
  readonly label: string;
  readonly title: string;
  readonly added: number;
  readonly kinds: readonly string[];
  readonly running: number;
  readonly overLimit: boolean;
  readonly x: number;
  readonly y: number;
  readonly showLabel: boolean;
  readonly highlighted: boolean;
  readonly dimmed: boolean;
}

const CHART_HEIGHT = 210;
const CHART_MARGIN = { top: 20, right: 20, bottom: 26 } as const;
const BAR_GAP = 2;

let nextClipId = 0;

/**
 * Graphical explanation of how a method's cyclomatic complexity was calculated:
 * 1) a stacked formula bar comparing `1 base + decision points` against the project maximum, and
 * 2) a cumulative step chart showing complexity rising across lines against the maximum.
 */
@Component({
  selector: 'app-complexity-breakdown',
  templateUrl: './complexity-breakdown.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class ComplexityBreakdownComponent {
  readonly breakdown = input.required<ComplexityBreakdown>();
  readonly selectedLine = input<number | null>(null);
  readonly activeKind = model<string | null>(null);
  readonly selectLine = output<number>();

  private readonly clipSeed = ++nextClipId;
  protected readonly underClipId = `complexity-under-${this.clipSeed}`;
  protected readonly overClipId = `complexity-over-${this.clipSeed}`;

  protected readonly width = hostWidth(640);
  protected readonly chartHeight = CHART_HEIGHT;
  protected readonly activeStopIndex = signal<number | undefined>(undefined);
  protected readonly format = compactNumber;

  protected readonly groups = computed<readonly ConstructGroup[]>(() => {
    const counts = new Map<string, number>();
    for (const p of this.breakdown().points) {
      counts.set(p.kind, (counts.get(p.kind) ?? 0) + 1);
    }
    return [...counts.entries()]
      .sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]))
      .map(([kind, count], i) => ({
        kind,
        count,
        ...PALETTE[i % PALETTE.length],
      }));
  });

  protected readonly overBy = computed(() =>
    Math.max(0, this.breakdown().complexity - this.breakdown().maximum),
  );

  protected readonly barLayout = computed(() => {
    const b = this.breakdown();
    const groups = this.groups();
    const totalWidth = Math.max(240, this.width() - 32);
    const scaleMax = Math.max(b.complexity, b.maximum, 1);
    const items: { key: string; label: string; count: number; fill: string }[] = [
      { key: 'base', label: 'Base path', count: 1, fill: 'fill-fg-muted/45' },
      ...groups.map((g) => ({ key: g.kind, label: g.kind, count: g.count, fill: g.fill })),
    ];
    const usable = Math.max(1, totalWidth - BAR_GAP * Math.max(0, items.length - 1));
    let cursor = 0;
    const segments: BarSegment[] = items.map((item) => {
      const w = Math.max(4, (item.count / scaleMax) * usable);
      const seg: BarSegment = {
        key: item.key,
        label: item.label,
        count: item.count,
        x: cursor,
        width: w,
        fill: item.fill,
      };
      cursor += w + BAR_GAP;
      return seg;
    });
    const usedWidth = Math.max(totalWidth, cursor - BAR_GAP);
    const limitX =
      b.maximum > 0 ? Math.min(usedWidth, Math.max(0, (b.maximum / scaleMax) * usable)) : null;
    const limitLabelX = limitX === null ? 0 : Math.min(Math.max(limitX, 28), usedWidth - 28);

    return { width: usedWidth, segments, limitX, limitLabelX };
  });

  protected readonly steps = computed<readonly ComplexityStep[]>(() => {
    const b = this.breakdown();
    return b.points.map((point, index) => {
      const running = index + 2;
      return {
        index: index + 1,
        point,
        running,
        overLimit: b.maximum > 0 && running > b.maximum,
      };
    });
  });

  protected readonly chartLayout = computed(() => {
    const b = this.breakdown();
    const active = this.activeKind();
    const selected = this.selectedLine();
    const chartWidth = Math.max(280, this.width() - 32);
    const ticks = niceTicks(Math.max(b.complexity, b.maximum, 1), 4);
    const top = ticks[ticks.length - 1];
    const endLabel = compactNumber(b.complexity);
    const left = 12 + 7 * Math.max(...ticks.map((t) => compactNumber(t).length));
    const right = Math.max(left + 100, chartWidth - CHART_MARGIN.right - 7 * endLabel.length);
    const bottom = CHART_HEIGHT - CHART_MARGIN.bottom;
    const plotHeight = bottom - CHART_MARGIN.top;
    const y = (value: number) => bottom - (value / top) * plotHeight;

    const byLine = new Map<number, { kinds: string[]; running: number }>();
    b.points.forEach((point, index) => {
      const running = index + 2;
      const entry = byLine.get(point.line);
      if (entry) {
        entry.kinds.push(point.kind);
        entry.running = running;
      } else {
        byLine.set(point.line, { kinds: [point.kind], running });
      }
    });

    const rawStops: {
      key: string;
      line: number | null;
      label: string;
      title: string;
      added: number;
      kinds: readonly string[];
      running: number;
    }[] = [
      {
        key: 'base',
        line: null,
        label: 'Base',
        title: 'Method entry (base path)',
        added: 1,
        kinds: [],
        running: 1,
      },
      ...[...byLine.entries()].map(([line, info]) => ({
        key: `line-${line}`,
        line,
        label: `L${line}`,
        title: `Line ${line}`,
        added: info.kinds.length,
        kinds: info.kinds,
        running: info.running,
      })),
    ];

    const step = rawStops.length > 1 ? (right - left) / (rawStops.length - 1) : 0;
    const every = Math.ceil(rawStops.length / Math.max(2, Math.floor((right - left) / 56)));
    const xAt = (i: number) => (rawStops.length > 1 ? left + step * i : left);

    const stops: ChartStop[] = rawStops.map((s, i) => ({
      ...s,
      overLimit: b.maximum > 0 && s.running > b.maximum,
      x: xAt(i),
      y: y(s.running),
      showLabel: (rawStops.length - 1 - i) % every === 0,
      highlighted: selected !== null && s.line === selected,
      dimmed: active !== null && (s.line === null || !s.kinds.includes(active)),
    }));

    let line = `M${stops[0].x},${stops[0].y}`;
    for (let i = 1; i < stops.length; i++) {
      line += `H${stops[i].x}V${stops[i].y}`;
    }
    if (stops.length === 1) {
      line = `M${left},${stops[0].y}H${right}`;
    }
    const lastX = stops.length === 1 ? right : stops[stops.length - 1].x;
    const area = `${line}L${lastX},${bottom}L${stops[0].x},${bottom}Z`;
    const maxY = b.maximum >= 1 ? y(b.maximum) : null;

    return {
      width: chartWidth,
      left,
      right,
      top: CHART_MARGIN.top,
      bottom,
      step,
      ticks: ticks.map((value) => ({ value, y: y(value) })),
      maxY,
      stops,
      line,
      area,
      end: stops[stops.length - 1],
      endX: lastX,
      endLabel,
    };
  });

  protected readonly chartTooltip = computed(() => {
    const index = this.activeStopIndex();
    const layout = this.chartLayout();
    const stop = index === undefined ? undefined : layout.stops[index];
    if (!stop) return undefined;
    return {
      stop,
      x: Math.min(Math.max(stop.x, 84), layout.width - 84),
    };
  });

  protected readonly summary = computed(() => {
    const b = this.breakdown();
    const parts = this.groups()
      .map((g) => `${g.count} ${g.kind}`)
      .join(', ');
    return parts
      ? `Cyclomatic complexity ${b.complexity} (maximum ${b.maximum}): 1 base path plus ${parts}.`
      : `Cyclomatic complexity ${b.complexity} (maximum ${b.maximum}): 1 base path.`;
  });

  protected toggleKind(kind: string): void {
    this.activeKind.update((current) => (current === kind ? null : kind));
  }

  protected onChartPointerMove(event: PointerEvent, svg: Element): void {
    const { left, step, stops } = this.chartLayout();
    if (stops.length === 0) return;
    const x = event.clientX - svg.getBoundingClientRect().left;
    const index = step > 0 ? Math.round((x - left) / step) : 0;
    this.activeStopIndex.set(Math.min(stops.length - 1, Math.max(0, index)));
  }

  protected onChartKeydown(event: KeyboardEvent): void {
    const stops = this.chartLayout().stops;
    const next = keyboardIndex(event.key, this.activeStopIndex(), stops.length);
    if (next !== undefined) {
      event.preventDefault();
      this.activeStopIndex.set(next);
    } else if (event.key === 'Enter' || event.key === ' ') {
      const idx = this.activeStopIndex();
      const line = idx === undefined ? null : (stops[idx]?.line ?? null);
      if (line !== null) {
        event.preventDefault();
        this.selectLine.emit(line);
      }
    }
  }

  protected onStopKeydown(event: KeyboardEvent, line: number): void {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      this.selectLine.emit(line);
    }
  }
}
