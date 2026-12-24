import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { Params, Router, RouterLink } from '@angular/router';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { severityParts } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { FindingsFiltersComponent } from '../../../analyses/components/findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../../../analyses/components/findings-table/findings-table.component';
import {
  DismissedFilter,
  FindingCategory,
  FindingFilter,
  hotspotOf,
  codeSmellOf,
  kindsOf,
  listQueryParams,
  toFindingGroupBy,
  toFindingSort,
} from '../../../analyses/models/finding.model';
import { AnalysesService } from '../../../analyses/services/analyses.service';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';

const toCategory = (value: unknown): FindingCategory =>
  value === 'advisories' || value === 'hotspots' || value === 'code-smells' ? value : 'code';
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
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    ProjectLoadErrorComponent,
    RouterLink,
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
  private readonly tabTitle = pageTitle(this.project, (p) => ['Issues', p.name]);

  protected readonly selectedBranch = computed(() => {
    // value() throws while the project is in an error state.
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly analysis = computed(() => this.selectedBranch()?.latestAnalysis ?? undefined);

  protected readonly categoryTabs = computed(() => {
    const a = this.analysis();
    if (!a) return [];
    return [
      {
        id: 'code' as const,
        param: null,
        label: 'Code issues',
        count: a.codeNewIssues + a.codeExistingIssues,
      },
      {
        id: 'code-smells' as const,
        param: 'code-smells',
        label: 'Code smells',
        count: (a.codeSmellNewIssues ?? 0) + (a.codeSmellExistingIssues ?? 0),
      },
      {
        id: 'hotspots' as const,
        param: 'hotspots',
        label: 'Security hotspots',
        count: (a.hotspotNewIssues ?? 0) + (a.hotspotExistingIssues ?? 0),
      },
      {
        id: 'advisories' as const,
        param: 'advisories',
        label: 'Advisories',
        count: a.advisoryNewIssues + a.advisoryExistingIssues,
      },
    ];
  });

  protected readonly filter = computed<FindingFilter>(() => ({
    kinds: kindsOf(this.category()),
    hotspot: hotspotOf(this.category()),
    codeSmell: codeSmellOf(this.category()),
    severity: this.severity(),
    ruleId: this.ruleId() || undefined,
    newOnly: this.newOnly(),
    dismissed: this.dismissed(),
    q: this.q() || undefined,
    sort: this.order(),
    // Dismissed findings are a list of their own, left flat.
    groupBy: this.dismissed() === 'only' ? 'none' : this.groupBy(),
    page: this.page(),
  }));

  protected readonly isFiltered = computed(() => {
    const f = this.filter();
    return !!(f.q || f.severity || f.ruleId || f.newOnly || f.dismissed);
  });

  /** Open issues of the latest analysis, and every dismissed issue of the branch (ADR 0045). */
  protected readonly findings = createInfiniteList(
    (page) =>
      this.analyses.findings(
        computed(() => this.analysis()?.id),
        computed(() => ({ ...this.filter(), page: page() })),
        'branch',
      ),
    {
      enabled: computed(() => !!this.analysis()?.id),
      resetKey: computed(() =>
        JSON.stringify({
          id: this.analysis()?.id,
          category: this.category(),
          severity: this.severity(),
          ruleId: this.ruleId(),
          newOnly: this.newOnly(),
          dismissed: this.dismissed(),
          q: this.q(),
          order: this.order(),
          groupBy: this.groupBy(),
        }),
      ),
    },
  );

  /** The analysis's open issues by severity, whatever the filter (from the facets). */
  protected readonly severityParts = computed(() => {
    const latest = this.findings.latest();
    return latest ? severityParts(latest.facets.severities) : [];
  });

  /** The list as query parameters for the finding pages it links to, which link back here. */
  protected readonly listParams = computed<Params>(() => {
    const filter = this.filter();
    const category = this.category();
    return {
      from: 'issues',
      branch: this.branch() ?? null,
      allBranches: this.allBranches() ? true : null,
      tab: category === 'code' ? 'findings' : category,
      severity: filter.severity ?? null,
      ruleId: filter.ruleId ?? null,
      newOnly: filter.newOnly ? true : null,
      dismissed: filter.dismissed ?? null,
      ...listQueryParams({ ...filter, groupBy: this.groupBy() }),
    };
  });

  protected applyFilter(change: Partial<FindingFilter>): void {
    const next = { ...this.filter(), ...change };
    void this.router.navigate([], {
      queryParams: {
        severity: next.severity ?? null,
        ruleId: next.ruleId ?? null,
        newOnly: next.newOnly ? true : null,
        dismissed: next.dismissed ?? null,
        ...listQueryParams({ ...next, groupBy: change.groupBy ?? this.groupBy() }),
        page: null,
      },
      queryParamsHandling: 'merge',
    });
  }

  /** The severity bar filters to the part selected, or back to every severity when it is selected again. */
  protected selectSeverity(key: string): void {
    const severity = toSeverity(key);
    this.applyFilter({ severity: severity === this.severity() ? undefined : severity });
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
