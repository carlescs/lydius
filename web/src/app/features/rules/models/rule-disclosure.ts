import { computed, linkedSignal, Signal, WritableSignal } from '@angular/core';
import { RuleGroup, RuleSection } from './rule.model';

/** Lists up to this long are shown open: closing them would only add clicks. */
export const OPEN_UP_TO = 50;

/**
 * Which plugins and groups of a list of rules are open (ADR 0085). A server has well over a thousand
 * rules, each with its own fields, so only the open groups are drawn. A short list, such as the result
 * of a search, starts open; `resetKey` (the filters) forgets what the user opened when it changes.
 */
export class RuleDisclosure {
  /** What the user opened or closed, over the default. */
  private readonly chosen: WritableSignal<Readonly<Record<string, boolean>>>;
  private readonly short: Signal<boolean>;

  constructor(
    private readonly groups: Signal<readonly RuleGroup[]>,
    resetKey: Signal<unknown>,
  ) {
    this.chosen = linkedSignal({ source: resetKey, computation: () => ({}) });
    this.short = computed(
      () => groups().reduce((sum, group) => sum + group.rules.length, 0) <= OPEN_UP_TO,
    );
  }

  isOpen(group: RuleGroup, section?: RuleSection): boolean {
    // Rules without a group have no heading to open them with.
    if (section?.label === null) return true;
    const fallback = section
      ? group.rules.length <= OPEN_UP_TO
      : this.short() || this.groups().length === 1;
    return this.chosen()[keyOf(group, section)] ?? fallback;
  }

  toggle(group: RuleGroup, section?: RuleSection): void {
    const open = !this.isOpen(group, section);
    this.chosen.update((chosen) => ({ ...chosen, [keyOf(group, section)]: open }));
  }
}

const keyOf = (group: RuleGroup, section?: RuleSection) =>
  section ? `${group.key}/${section.label}` : group.key;
