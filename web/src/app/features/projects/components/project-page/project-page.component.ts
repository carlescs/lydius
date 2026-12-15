import { ScrollingModule } from '@angular/cdk/scrolling';
import { formatDate, DOCUMENT } from '@angular/common';
import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
  numberAttribute,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { GateVerdictComponent } from '../../../../components/gate-verdict/gate-verdict.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { AnalysisSummary, hasBlockingIssues, SEVERITIES } from '../../../../models/analysis.model';
import {
  BarPart,
  ColumnDatum,
  LineDatum,
  SEVERITY_SERIES,
  severityParts,
} from '../../../../models/chart.model';
import { coverageLinePoints, trendColumns } from '../../../../models/trend-charts';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { AuthService } from '../../../../services/auth.service';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';

/**
 * `/projects/:projectId?branch=<name>&allBranches=true&page=<n>`: the analyses tab of a project,
 * with the latest analysis of a branch, its issues and coverage over the latest analyses and the
 * branch's history.
 */
@Component({
  selector: 'app-project-page',
  imports: [
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    RouterLink,
    ScrollingModule,
    ColumnChartComponent,
    LineChartComponent,
    IconComponent,
    SegmentedBarComponent,
    GateBadgeComponent,
    GateVerdictComponent,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
    ShortShaPipe,
    CoveragePercentPipe,
    ProjectHeaderComponent,
  ],
  templateUrl: './project-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);
  private readonly locale = inject(LOCALE_ID);
  protected readonly isAdmin = inject(AuthService).isAdmin;
  /** This dashboard's address, which the CLI's `--server` takes. */
  protected readonly serverUrl = inject(DOCUMENT).location.origin;
  private readonly percent = new CoveragePercentPipe();

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: branch name. Defaults to the main branch. */
  readonly branch = input<string | undefined>();
  /** Query parameter: show branches outside the project's active day window. */
  readonly allBranches = input(false, { transform: booleanAttribute });
  /** Query parameter: history page, from 1. */
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  /**
   * The latest analysis's issue counts. New and existing ones open the project's issues tab (filtered to
   * match); fixed ones are gone from the branch, so they open the analysis's fixed tab.
   */
  protected readonly issuePanels: readonly {
    readonly label: string;
    readonly short: string;
    readonly count: keyof Pick<
      AnalysisSummary,
      'codeNewIssues' | 'codeExistingIssues' | 'fixedIssues'
    >;
    readonly target: 'issues' | 'analysis';
    readonly queryParams: Record<string, string | boolean>;
  }[] = [
    {
      label: 'New issues',
      short: 'New',
      count: 'codeNewIssues',
      target: 'issues',
      queryParams: { newOnly: true },
    },
    {
      label: 'Existing issues',
      short: 'Existing',
      count: 'codeExistingIssues',
      target: 'issues',
      queryParams: {},
    },
    {
      label: 'Fixed issues',
      short: 'Fixed',
      count: 'fixedIssues',
      target: 'analysis',
      queryParams: { tab: 'fixed' },
    },
  ];

  protected readonly project = this.service.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });
  private readonly tabTitle = pageTitle(this.project, (p) => [p.name]);

  protected readonly selectedBranch = computed(() => {
    // value() throws while the project is in an error state.
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  /**
   * Whether the latest analysis lists issues failing its gate: the verdict links to them, and "Open analysis" then
   * opens the whole list (ADR 0070).
   */
  protected readonly hasBlocking = hasBlockingIssues;

  protected readonly trackByAnalysisId = (_: number, a: AnalysisSummary) => a.id;

  protected readonly history = createInfiniteList(
    (page) =>
      this.service.branchHistory(
        computed(() => this.selectedBranch()?.id),
        page,
      ),
    {
      enabled: computed(() => !!this.selectedBranch()?.id),
      resetKey: computed(() => this.selectedBranch()?.id ?? ''),
    },
  );

  protected readonly trend = this.service.branchTrend(computed(() => this.selectedBranch()?.id));

  /** The latest analysis's issues by severity, from the trend's newest point when it is that analysis. */
  protected readonly latestSeverities = computed((): BarPart[] | undefined => {
    const latest = this.selectedBranch()?.latestAnalysis;
    const newest = this.trend.value()?.at(-1);
    if (!latest || newest?.analysis.id !== latest.id) return undefined;
    const parts = severityParts(newest.severities);
    return parts.some((p) => p.value > 0) ? parts : undefined;
  });

  /** The latest analysis's dependency advisories by severity; undefined when there are none. */
  protected readonly latestAdvisorySeverities = computed((): BarPart[] | undefined => {
    const latest = this.selectedBranch()?.latestAnalysis;
    const newest = this.trend.value()?.at(-1);
    if (!latest || newest?.analysis.id !== latest.id) return undefined;
    const parts = severityParts(newest.advisorySeverities ?? []);
    return parts.some((p) => p.value > 0) ? parts : undefined;
  });

  /** Most severe at the bottom of each column. */
  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);

  protected readonly trendColumns = computed(() =>
    trendColumns(this.projectId(), this.trend.value() ?? [], this.locale),
  );

  /** Line coverage of the trend's analyses that uploaded coverage, oldest first. */
  protected readonly coveragePoints = computed(() =>
    coverageLinePoints(this.projectId(), this.trend.value() ?? [], this.locale, this.percent),
  );

  protected readonly formatPercent = (value: number) => this.percent.transform(value);

  /** The main branch is the default, so it stays out of the URL. */
  protected readonly branchParam = computed(() => {
    const branch = this.selectedBranch();
    return branch && !branch.isMain ? branch.name : null;
  });

  protected openSeverity(severity: string): void {
    void this.router.navigate(['/projects', this.projectId(), 'issues'], {
      queryParams: { branch: this.branchParam(), severity },
    });
  }

  protected openAdvisorySeverity(severity: string): void {
    void this.router.navigate(['/projects', this.projectId(), 'issues'], {
      queryParams: { branch: this.branchParam(), category: 'advisories', severity },
    });
  }

  protected selectBranch(name: string): void {
    void this.router.navigate([], {
      queryParams: { branch: name, page: null },
      queryParamsHandling: 'merge',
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
