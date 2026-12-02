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
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { FindingFilter } from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';
import { FindingsFiltersComponent } from '../findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../findings-table/findings-table.component';

const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);

/**
 * `/analyses/:analysisId?severity=High&ruleId=…&newOnly=true&page=2`: an analysis and its
 * findings. The filter lives in the query string so filtered views can be linked and reloaded.
 */
@Component({
  selector: 'app-analysis-page',
  imports: [
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    PagerComponent,
    ShortShaPipe,
    FindingsFiltersComponent,
    FindingsTableComponent,
  ],
  templateUrl: './analysis-page.component.html',
  styleUrl: './analysis-page.component.scss',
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
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly filter = computed<FindingFilter>(() => ({
    severity: this.severity(),
    ruleId: this.ruleId() || undefined,
    newOnly: this.newOnly(),
    page: this.page(),
  }));

  protected readonly detail = this.service.analysis(this.analysisId);
  protected readonly findings = this.service.findings(this.analysisId, this.filter);

  protected applyFilter(change: Partial<FindingFilter>): void {
    const next = { ...this.filter(), ...change, page: 1 };
    void this.router.navigate([], {
      queryParams: {
        severity: next.severity ?? null,
        ruleId: next.ruleId ?? null,
        newOnly: next.newOnly ? true : null,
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
