import { computed, signal } from '@angular/core';
import { FindingItem } from './finding.model';

/** The most findings the server dismisses at once. */
export const MAX_DISMISSED_AT_ONCE = 500;

/** The findings ticked in a list, to dismiss them together. Dismissed findings cannot be ticked. */
export class FindingSelection {
  private readonly ids = signal<ReadonlySet<number>>(new Set());

  readonly count = computed(() => this.ids().size);
  readonly all = computed(() => [...this.ids()]);

  /** Whether all, some or none of the findings that can be ticked are; null when none can be. */
  stateOf(findings: readonly FindingItem[]): 'all' | 'some' | 'none' | null {
    const open = findings.filter((f) => !f.dismissal);
    if (open.length === 0) return null;
    const ticked = open.filter((f) => this.ids().has(f.id)).length;
    if (ticked === 0) return 'none';
    return ticked === open.length ? 'all' : 'some';
  }

  set(findings: readonly FindingItem[], ticked: boolean): void {
    this.ids.update((ids) => {
      const next = new Set(ids);
      for (const finding of findings) {
        if (ticked && !finding.dismissal) next.add(finding.id);
        else next.delete(finding.id);
      }
      return next;
    });
  }

  clear(): void {
    this.ids.set(new Set());
  }
}
