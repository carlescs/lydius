import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import {
  ActiveFilter,
  ToolbarOption,
} from '../../../../components/list-toolbar/list-toolbar.model';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import {
  DismissedFilter,
  FindingFacets,
  FindingFilter,
  FindingGroupBy,
  FindingSort,
} from '../../models/finding.model';

const SORTS: readonly ToolbarOption[] = [
  { value: '', label: 'Severity' },
  { value: 'location', label: 'Location' },
  { value: 'rule', label: 'Rule' },
];

const GROUPS: readonly ToolbarOption[] = [
  { value: 'none', label: 'None' },
  { value: 'ruleGroup', label: 'Rule group' },
  { value: 'rule', label: 'Rule' },
  { value: 'file', label: 'File' },
  { value: 'severity', label: 'Severity' },
];

/**
 * The findings toolbar (ADR 0058): search, severity, rule, dismissed and "new only" filters, sort and group by,
 * with a result count and chips for what is set. Options and counts come from the facets, and options without
 * findings are left out.
 */
@Component({
  selector: 'app-findings-filters',
  imports: [ListToolbarComponent],
  templateUrl: './findings-filters.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsFiltersComponent {
  readonly facets = input.required<FindingFacets>();
  readonly filter = input.required<FindingFilter>();
  /** Findings matching the filter, for the summary. */
  readonly total = input<number>();
  /** The grouping in effect (the page resolves `auto`). Omit to leave out the group control. */
  readonly groupBy = input<FindingGroupBy | null>(null);
  /**
   * Set where the page sorts by the table's headers and filters severities with the severity bar: the toolbar's own
   * sort and severity controls then show only on narrow screens, where those are not at hand.
   */
  readonly controlsElsewhere = input(false);
  /** Emits the changed part of the filter; the page resets to 1. */
  readonly filterChange = output<Partial<FindingFilter>>();

  protected readonly sorts = SORTS;
  protected readonly groups = GROUPS;

  protected readonly severities = computed(() => {
    const counts = new Map(this.facets().severities.map((s) => [s.severity, s.count]));
    return SEVERITIES.map((severity) => ({ severity, count: counts.get(severity) ?? 0 })).filter(
      (s) => s.count > 0 || s.severity === this.filter().severity,
    );
  });

  /** Rules with findings, in sections by rule group when there is more than one group. */
  protected readonly ruleSections = computed(() => {
    const selected = this.filter().ruleId;
    const rules = this.facets().rules.filter((r) => r.count > 0 || r.ruleId === selected);
    const sections = new Map<string, typeof rules>();
    for (const rule of rules) {
      const key = rule.group || 'Other';
      sections.set(key, [...(sections.get(key) ?? []), rule]);
    }
    return [...sections.entries()]
      .map(([label, items]) => ({ label, rules: items }))
      .sort((a, b) => {
        if (a.label === 'Other') return 1;
        return b.label === 'Other' ? -1 : a.label.localeCompare(b.label);
      });
  });

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => {
    const f = this.filter();
    const chips: ActiveFilter[] = [];
    if (f.blocking) chips.push({ key: 'blocking', label: 'Failing the gate' });
    if (f.q) chips.push({ key: 'q', label: `“${f.q}”` });
    if (f.severity) chips.push({ key: 'severity', label: f.severity });
    if (f.ruleId) chips.push({ key: 'ruleId', label: f.ruleId });
    if (f.newOnly) chips.push({ key: 'newOnly', label: 'New only' });
    if (f.existingOnly) chips.push({ key: 'existingOnly', label: 'Existing only' });
    if (f.dismissed) {
      chips.push({
        key: 'dismissed',
        label: f.dismissed === 'only' ? 'Only dismissed' : 'Including dismissed',
      });
    }
    return chips;
  });

  protected readonly summary = computed(() => {
    const total = this.total();
    if (total === undefined) return '';
    const open = this.facets().severities.reduce((sum, s) => sum + s.count, 0);
    const filtered = this.activeFilters().length > 0 && !this.filter().dismissed;
    const noun = (filtered ? open : total) === 1 ? 'finding' : 'findings';
    return filtered ? `${total} of ${open} ${noun}` : `${total} ${noun}`;
  });

  protected setSeverity(value: string): void {
    this.filterChange.emit({ severity: (value || undefined) as Severity | undefined });
  }

  protected setRule(value: string): void {
    this.filterChange.emit({ ruleId: value || undefined });
  }

  protected setDismissed(value: string): void {
    this.filterChange.emit({ dismissed: (value || undefined) as DismissedFilter | undefined });
  }

  protected setNewOnly(value: boolean): void {
    // New and existing exclude each other.
    this.filterChange.emit(
      value && this.filter().existingOnly
        ? { newOnly: true, existingOnly: false }
        : { newOnly: value },
    );
  }

  protected setSort(value: string): void {
    this.filterChange.emit({ sort: (value || undefined) as FindingSort | undefined });
  }

  protected setGroupBy(value: string): void {
    this.filterChange.emit({ groupBy: value as FindingGroupBy });
  }

  protected remove(key: string): void {
    switch (key) {
      case 'q':
        return this.filterChange.emit({ q: undefined });
      case 'severity':
        return this.setSeverity('');
      case 'ruleId':
        return this.setRule('');
      case 'newOnly':
        return this.setNewOnly(false);
      case 'existingOnly':
        return this.filterChange.emit({ existingOnly: false });
      case 'blocking':
        return this.filterChange.emit({ blocking: false });
      default:
        return this.setDismissed('');
    }
  }

  protected clear(): void {
    this.filterChange.emit({
      q: undefined,
      severity: undefined,
      ruleId: undefined,
      newOnly: false,
      existingOnly: false,
      dismissed: undefined,
      blocking: false,
    });
  }
}
