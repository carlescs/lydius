import { DatePipe } from '@angular/common';
import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { severityParts } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { DismissedFilter, FindingFilter } from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';
import { FindingsFiltersComponent } from '../findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../findings-table/findings-table.component';

const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);
const toDismissed = (value: unknown): DismissedFilter | undefined =>
  value === 'show' || value === 'only' ? value : undefined;

type AnalysisTab = 'findings' | 'fixed';

/**
 * `/analyses/:analysisId?severity=High&ruleId=…&newOnly=true&dismissed=show&page=2`: an analysis and its
 * findings. Dismissed ones are hidden by default, and only those dismissed from this analysis's own
 * findings are listed. The filter lives in the query string so filtered views can be linked and reloaded. `?tab=fixed&page=2` shows instead the baseline's findings that this analysis fixed.
 */
@Component({
  selector: 'app-analysis-page',
  imports: [
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    IconComponent,
    PagerComponent,
    SegmentedBarComponent,
    ShortShaPipe,
    FindingsFiltersComponent,
    FindingsTableComponent,
  ],
  templateUrl: './analysis-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AnalysisPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(AnalysesService);

  /** Route parameter. */
  readonly analysisId = input.required<string>();
  /** Query parameters. */
  readonly severity = input(undefined, { transform: toSeverity });
  readonly ruleId = input<string | undefined>();
  readonly newOnly = input(false, { transform: booleanAttribute });
  /** `show` or `only`; dismissed findings are hidden when missing. */
  readonly dismissed = input(undefined, { transform: toDismissed });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });
  /** Query parameter; the findings when missing or unknown. */
  readonly tab = input<string | undefined>();

  protected readonly tabs: readonly { readonly id: AnalysisTab; readonly label: string }[] = [
    { id: 'findings', label: 'Findings' },
    { id: 'fixed', label: 'Fixed' },
  ];
  protected readonly currentTab = computed<AnalysisTab>(() =>
    this.tab() === 'fixed' ? 'fixed' : 'findings',
  );

  protected readonly filter = computed<FindingFilter>(() => ({
    severity: this.severity(),
    ruleId: this.ruleId() || undefined,
    newOnly: this.newOnly(),
    dismissed: this.dismissed(),
    page: this.page(),
  }));

  protected readonly detail = this.service.analysis(this.analysisId);
  // Each tab loads only while it is shown.
  protected readonly findings = this.service.findings(
    computed(() => (this.currentTab() === 'findings' ? this.analysisId() : undefined)),
    this.filter,
  );
  protected readonly fixed = this.service.fixed(
    // A first analysis has no baseline, so nothing to ask for.
    computed(() =>
      this.currentTab() === 'fixed' &&
      this.detail.hasValue() &&
      this.detail.value().analysis.baselineAnalysisId
        ? this.analysisId()
        : undefined,
    ),
    this.page,
  );

  /** The analysis's findings by severity, whatever the filter (from the facets). */
  protected readonly severityParts = computed(() =>
    this.findings.hasValue() ? severityParts(this.findings.value().facets.severities) : [],
  );

  protected applyFilter(change: Partial<FindingFilter>): void {
    const next = { ...this.filter(), ...change, page: 1 };
    void this.router.navigate([], {
      queryParams: {
        severity: next.severity ?? null,
        ruleId: next.ruleId ?? null,
        newOnly: next.newOnly ? true : null,
        dismissed: next.dismissed ?? null,
        page: null,
      },
    });
  }

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
