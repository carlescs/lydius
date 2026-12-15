import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { BarPart } from '../../../models/chart.model';
import { hostWidth } from '../chart-scale';

/** Surface gap between parts, in pixels (Tailwind `gap-0.5`). */
const GAP = 2;

/**
 * A whole split into parts, e.g. findings by severity. `tall` (28px) prints each part's count
 * inside it when it fits and names the parts in a legend, adding the counts that did not fit;
 * `thin` (8px) is a compact figure for table rows, with the counts in its accessible name and
 * tooltips. Parts at zero draw nothing. With `selectable`, parts are buttons that emit their key, at least 24px wide
 * so a small part stays a target, and `selected` marks the one in use.
 */
@Component({
  selector: 'app-segmented-bar',
  templateUrl: './segmented-bar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative block' },
})
export class SegmentedBarComponent {
  readonly parts = input.required<readonly BarPart[]>();
  /** Accessible name: what the whole is. */
  readonly label = input.required<string>();
  readonly variant = input<'tall' | 'thin'>('tall');
  readonly selectable = input(false);
  /** With `selectable`: the part the list is filtered to; the others are dimmed. */
  readonly selected = input<string | undefined>(undefined);
  readonly partSelect = output<string>();

  protected readonly width = hostWidth(480);
  protected readonly active = signal<string | undefined>(undefined);

  protected readonly view = computed(() => {
    const visible = this.parts().filter((p) => p.value > 0);
    const total = visible.reduce((sum, p) => sum + p.value, 0);
    const room = this.width() - GAP * Math.max(0, visible.length - 1);
    const parts = visible.map((part) => {
      const share = total > 0 ? part.value / total : 0;
      const text = part.value.toLocaleString('en-US');
      return {
        part,
        share,
        percent: Math.round(share * 100),
        text,
        // Printed inside only with comfortable padding on both sides.
        fits: share * room >= 7 * text.length + 16,
      };
    });
    const description = parts.map((p) => `${p.part.label}: ${p.text} (${p.percent}%)`).join(', ');
    return { parts, total, description };
  });

  protected readonly tooltip = computed(() => {
    const key = this.active();
    const { parts } = this.view();
    const index = parts.findIndex((p) => p.part.key === key);
    if (index < 0) return undefined;
    // Centre of the part, from the shares before it.
    const before = parts.slice(0, index).reduce((sum, p) => sum + p.share, 0);
    const x = (before + parts[index].share / 2) * this.width();
    return { item: parts[index], x: Math.min(Math.max(x, 72), this.width() - 72) };
  });
}
