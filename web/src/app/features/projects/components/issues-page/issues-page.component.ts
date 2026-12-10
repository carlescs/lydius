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
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { severityParts } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { FindingsFiltersComponent } from '../../../analyses/components/findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../../../analyses/components/findings-table/findings-table.component';
import {
  DismissedFilter,
  FindingCategory,
  FindingFilter,
  kindsOf,
  listQueryParams,
  toFindingGroupBy,
  toFindingSort,
} from '../../../analyses/models/finding.model';
import { effectiveGroupBy } from '../../../analyses/models/finding-groups';
import { AnalysesService } from '../../../analyses/services/analyses.service';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';

const toCategory = (value: unknown): FindingCategory =>
  value === 'advisories' ? 'advisories' : 'code';
const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);
const toDismissed = (value: unknown): DismissedFilter | undefined =>
  value === 'show' || value === 'only' ? value : undefined;

/**
 * `/projects/:projectId/issues?branch=…&severity=High&ruleId=…&newOnly=true&dismissed=show&page=2`: the
 * issues tab of a project: the findings of the latest analysis of a branch (the main branch by default),
 * filtered as on the analysis page. Its dismissed filter shows every dismissed issue of the branch, also
 * those the latest analysis no longer reports. All page state lives in the query string.
 */
@Component({
  selector: 'app-issues-page',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    RouterLink,
    PagerComponent,
    SegmentedBarComponent,
    ShortShaPipe,
    FindingsFiltersComponent,
    FindingsTableComponent,
    ProjectHeaderComponent,
  ],
  templateUrl: './issues-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IssuesPageComponent {
  private readonly router = inject(Router);
  private readonly projects = inject(ProjectsService);
  private readonly analyses = inject(AnalysesService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameters. */
  readonly branch = input<string | undefined>();
  readonly allBranches = input(false, { transform: booleanAttribute });
  readonly severity = input(undefined, { transform: toSeverity });
  /** `code` (the default) or `advisories`: code issues and dependency advisories are listed apart (ADR 0057). */
  readonly category = input('code', { transform: toCategory });
  readonly ruleId = input<string | undefined>();
  readonly newOnly = input(false, { transform: booleanAttribute });
  /** `show` or `only`; dismissed findings are hidden when missing. */
  readonly dismissed = input(undefined, { transform: toDismissed });
  /** Text search, order (`?order=location` or `rule`) and group by (ADR 0058); `auto` groups long lists by rule group. */
  readonly q = input<string | undefined>();
  readonly order = input(undefined, { transform: toFindingSort });
  readonly groupBy = input('auto', { transform: toFindingGroupBy });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly project = this.projects.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });
  /** Names the browser tab after the loaded page. */
  private readonly tabTitle = pageTitle(() => {
    if (!this.project.hasValue()) return null;
    const p = this.project.value();
    return ['Issues', p.name];
  });

  protected readonly selectedBranch = computed(() => {
    // value() throws while the project is in an error state.
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly analysis = computed(() => this.selectedBranch()?.latestAnalysis ?? undefined);

  protected readonly filter = computed<FindingFilter>(() => ({
    kinds: kindsOf(this.category()),
    severity: this.severity(),
    ruleId: this.ruleId() || undefined,
    newOnly: this.newOnly(),
    dismissed: this.dismissed(),
    q: this.q() || undefined,
    sort: this.order(),
    groupBy: this.groupBy(),
    page: this.page(),
  }));

  protected readonly isFiltered = computed(() => {
    const f = this.filter();
    return !!(f.q || f.severity || f.ruleId || f.newOnly || f.dismissed);
  });

  /** Open issues of the latest analysis, and every dismissed issue of the branch (ADR 0045). */
  protected readonly findings = this.analyses.findings(
    computed(() => this.analysis()?.id),
    this.filter,
    'branch',
  );

  /** The analysis's open issues by severity, whatever the filter (from the facets). */
  protected readonly severityParts = computed(() =>
    this.findings.hasValue() ? severityParts(this.findings.value().facets.severities) : [],
  );

  /** The grouping in effect: `auto` is flat for short lists and rule groups for long ones. */
  protected readonly effectiveGroupBy = computed(() => {
    const result = this.findings.hasValue() ? this.findings.value() : undefined;
    return this.dismissed() === 'only'
      ? 'none'
      : effectiveGroupBy(this.groupBy(), result?.total ?? 0);
  });

  protected applyFilter(change: Partial<FindingFilter>): void {
    const next = { ...this.filter(), ...change };
    void this.router.navigate([], {
      queryParams: {
        severity: next.severity ?? null,
        ruleId: next.ruleId ?? null,
        newOnly: next.newOnly ? true : null,
        dismissed: next.dismissed ?? null,
        ...listQueryParams(next),
        page: null,
      },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilter(): void {
    this.applyFilter({
      q: undefined,
      severity: undefined,
      ruleId: undefined,
      newOnly: false,
      dismissed: undefined,
    });
  }

  /** A branch has its own issues, so its filter does not carry over. */
  protected selectBranch(name: string): void {
    void this.router.navigate([], {
      queryParams: { branch: name, allBranches: this.allBranches() ? true : null },
    });
  }

  protected toggleAllBranches(includeAll: boolean): void {
    void this.router.navigate([], {
      queryParams: { allBranches: includeAll ? true : null },
      queryParamsHandling: 'merge',
    });
  }

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
