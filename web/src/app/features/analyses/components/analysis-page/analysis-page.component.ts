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
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { COVERAGE_SORTS, CoverageFilter, CoverageSort } from '../../models/coverage.model';
import { DismissedFilter, FindingFilter } from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';
import { CoverageTabComponent } from '../coverage-tab/coverage-tab.component';
import { FindingsFiltersComponent } from '../findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../findings-table/findings-table.component';

const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);
const toCoverageSort = (value: unknown): CoverageSort =>
  COVERAGE_SORTS.find((s) => s.value === value)?.value ?? 'Uncovered';
const toDismissed = (value: unknown): DismissedFilter | undefined =>
  value === 'show' || value === 'only' ? value : undefined;

type AnalysisTab = 'findings' | 'fixed' | 'coverage';

/**
 * `/analyses/:analysisId?severity=High&ruleId=…&newOnly=true&dismissed=show&page=2`: an analysis and its
 * findings. Dismissed ones are hidden by default, and only those dismissed from this analysis's own
 * findings are listed. The filter lives in the query string so filtered views can be linked and reloaded. `?tab=fixed&page=2` shows instead the baseline's findings that this analysis fixed,
 * and `?tab=coverage&file=…&newOnly=true&sort=Coverage&page=2` its code coverage (ADR 0048).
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
    CoveragePercentPipe,
    CoverageTabComponent,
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
  /** Query parameters of the coverage tab. */
  readonly file = input<string | undefined>();
  readonly sort = input('Uncovered', { transform: toCoverageSort });

  protected readonly tabs: readonly { readonly id: AnalysisTab; readonly label: string }[] = [
    { id: 'findings', label: 'Findings' },
    { id: 'fixed', label: 'Fixed' },
    { id: 'coverage', label: 'Coverage' },
  ];
  protected readonly currentTab = computed<AnalysisTab>(() => {
    const tab = this.tab();
    return tab === 'fixed' || tab === 'coverage' ? tab : 'findings';
  });

  protected readonly coverageFilter = computed<CoverageFilter>(() => ({
    file: this.file() || undefined,
    newOnly: this.newOnly(),
    sort: this.sort(),
    page: this.page(),
  }));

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

  protected applyCoverageFilter(change: Partial<CoverageFilter>): void {
    const next = { ...this.coverageFilter(), ...change };
    void this.router.navigate([], {
      queryParams: {
        tab: 'coverage',
        file: next.file ?? null,
        newOnly: next.newOnly ? true : null,
        sort: next.sort === 'Uncovered' ? null : next.sort,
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
