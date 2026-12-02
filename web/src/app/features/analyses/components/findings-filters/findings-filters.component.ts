import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { FindingFacets, FindingFilter } from '../../models/finding.model';

/** Severity, rule and "new only" controls. Options and counts come from the facets. */
@Component({
  selector: 'app-findings-filters',
  templateUrl: './findings-filters.component.html',
  styleUrl: './findings-filters.component.scss',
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
    return !!f.severity || !!f.ruleId || f.newOnly;
  });

  protected setSeverity(value: string): void {
    this.filterChange.emit({ severity: (value || undefined) as Severity | undefined });
  }

  protected setRule(value: string): void {
    this.filterChange.emit({ ruleId: value || undefined });
  }

  protected setNewOnly(value: boolean): void {
    this.filterChange.emit({ newOnly: value });
  }

  protected clear(): void {
    this.filterChange.emit({ severity: undefined, ruleId: undefined, newOnly: false });
  }
}
