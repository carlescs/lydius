import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { SEVERITIES } from '../../../../models/analysis.model';
import { NO_RULE_FILTER, RULE_TYPES, RuleFilter, ruleFilterChips } from '../../models/rule-filter';
import { RULE_STATES, RuleDefinition } from '../../models/rule.model';

/** Changes to the filters, as query parameters: null empties one. */
export type RuleFilterChange = Partial<Record<keyof RuleFilter, string | null>>;

/** Search and filters of a list of rules: the server's in Settings, or a project's. */
@Component({
  selector: 'app-rule-toolbar',
  imports: [ListToolbarComponent],
  templateUrl: './rule-toolbar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RuleToolbarComponent {
  readonly rules = input.required<readonly RuleDefinition[]>();
  readonly filter = input.required<RuleFilter>();
  /** Rules left by the filters. */
  readonly shown = input.required<number>();
  /** Rules set up differently from their default. */
  readonly changedCount = input.required<number>();

  readonly filterChange = output<RuleFilterChange>();

  protected readonly ruleStates = RULE_STATES;
  protected readonly severities = SEVERITIES;
  protected readonly types = RULE_TYPES;
  protected readonly plugins = computed(() => {
    const names = new Map(
      this.rules().flatMap((r) => (r.pluginId ? [[r.pluginId, r.pluginName ?? r.pluginId]] : [])),
    );
    return [...names].map(([value, label]) => ({ value, label }));
  });
  protected readonly chips = computed(() => ruleFilterChips(this.filter(), this.plugins()));
  protected readonly summary = computed(() => {
    const total = this.rules().length;
    const all = `${total} ${total === 1 ? 'rule' : 'rules'}`;
    return this.chips().length > 0 ? `${this.shown()} of ${all}` : all;
  });

  protected set(name: string, value: string): void {
    this.filterChange.emit({ [name]: value || null });
  }

  protected clear(): void {
    this.filterChange.emit(NO_RULE_FILTER);
  }
}
