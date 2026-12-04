import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { DismissedFilter, FindingFacets, FindingFilter } from '../../models/finding.model';

/** Severity, rule, dismissed and "new only" controls. Options and counts come from the facets. */
@Component({
  selector: 'app-findings-filters',
  templateUrl: './findings-filters.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsFiltersComponent {
  readonly facets = input.required<FindingFacets>();
  readonly filter = input.required<FindingFilter>();
  /** Emits the changed part of the filter; the page resets to 1. */
  readonly filterChange = output<Partial<FindingFilter>>();

  protected readonly severities = computed(() => {
    const counts = new Map(this.facets().severities.map((s) => [s.severity, s.count]));
    return SEVERITIES.map((severity) => ({ severity, count: counts.get(severity) ?? 0 })).filter(
      (s) => s.count > 0 || s.severity === this.filter().severity,
    );
  });

  protected readonly hasFilter = computed(() => {
    const f = this.filter();
    return !!f.severity || !!f.ruleId || f.newOnly || !!f.dismissed;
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
    this.filterChange.emit({ newOnly: value });
  }

  protected clear(): void {
    this.filterChange.emit({
      severity: undefined,
      ruleId: undefined,
      newOnly: false,
      dismissed: undefined,
    });
  }
}
