import { ChangeDetectionStrategy, Component, computed, input, model, output } from '@angular/core';
import { hostWidth } from '../../../../components/charts/chart-scale';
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

interface FlowStep {
  readonly index: number;
  readonly point: ComplexityPoint;
  readonly running: number;
  readonly overLimit: boolean;
  readonly y: number;
  readonly diamond: string;
  readonly arc: string;
  readonly fill: string;
  readonly stroke: string;
  readonly highlighted: boolean;
  readonly dimmed: boolean;
}

const SPINE_X = 32;
const ROW_HEIGHT = 40;
const ENTRY_Y = 24;
const FIRST_STEP_Y = 68;
const BAR_GAP = 2;

/**
 * Graphical explanation of how a method's cyclomatic complexity was calculated:
 * 1) a stacked formula bar comparing `1 base + decision points` against the project maximum, and
 * 2) an SVG decision-path flow diagram showing each `+1` branch in source order and where it crosses the limit.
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

  protected readonly width = hostWidth(640);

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

  protected readonly paletteByKind = computed(() => {
    const map = new Map<string, ConstructGroup>();
    for (const g of this.groups()) {
      map.set(g.kind, g);
    }
    return map;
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

  protected readonly flowLayout = computed(() => {
    const b = this.breakdown();
    const byKind = this.paletteByKind();
    const active = this.activeKind();
    const selected = this.selectedLine();
    const width = Math.max(300, this.width() - 48);

    let thresholdY: number | null = null;
    const steps: FlowStep[] = b.points.map((point, index) => {
      const running = index + 2;
      const y = FIRST_STEP_Y + index * ROW_HEIGHT;
      if (thresholdY === null && b.maximum >= 1 && running > b.maximum) {
        thresholdY = y - ROW_HEIGHT / 2;
      }
      const style = byKind.get(point.kind) ?? PALETTE[0];
      const matchesFilter = active === null || active === point.kind;
      const matchesLine = selected !== null && selected === point.line;
      return {
        index: index + 1,
        point,
        running,
        overLimit: running > b.maximum,
        y,
        diamond: `M${SPINE_X},${y - 7}L${SPINE_X + 7},${y}L${SPINE_X},${y + 7}L${SPINE_X - 7},${y}Z`,
        arc: `M${SPINE_X + 7},${y}C${SPINE_X + 42},${y} ${SPINE_X + 42},${y + 22} ${SPINE_X},${y + 22}`,
        fill: style.fill,
        stroke: style.stroke,
        highlighted: matchesLine,
        dimmed: !matchesFilter,
      };
    });

    const exitY =
      steps.length > 0 ? FIRST_STEP_Y + steps.length * ROW_HEIGHT + 6 : FIRST_STEP_Y + 6;
    const height = exitY + 26;

    return {
      width,
      height,
      spineX: SPINE_X,
      entryY: ENTRY_Y,
      exitY,
      thresholdY,
      steps,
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

  protected onStepKeydown(event: KeyboardEvent, line: number): void {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      this.selectLine.emit(line);
    }
  }
}
