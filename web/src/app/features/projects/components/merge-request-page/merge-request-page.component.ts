import { ScrollingModule } from '@angular/cdk/scrolling';
import { formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  LOCALE_ID,
  numberAttribute,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { AnalysisSummary, SEVERITIES } from '../../../../models/analysis.model';
import { ColumnDatum, LineDatum, SEVERITY_SERIES } from '../../../../models/chart.model';
import { coverageLinePoints, trendColumns } from '../../../../models/trend-charts';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { SidebarService } from '../../../../services/sidebar.service';
import { projectMenuScope } from '../../project-menus';
import { ProjectsService } from '../../services/projects.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { CodeHostPipe } from '../../../../pipes/code-host.pipe';

/**
 * `/projects/:projectId/merge-requests/:mrId?page=<n>`: summary, severity trend, and runs
 * history of a single merge/pull request.
 */
@Component({
  selector: 'app-merge-request-page',
  imports: [
    CodeHostPipe,
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    RouterLink,
    ScrollingModule,
    ColumnChartComponent,
    LineChartComponent,
    GateBadgeComponent,
    IconComponent,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
    ShortShaPipe,
    PageHeaderComponent,
  ],
  templateUrl: './merge-request-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MergeRequestPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);
  private readonly locale = inject(LOCALE_ID);
  private readonly percent = new CoveragePercentPipe();

  constructor() {
    // Without the project header, the page names the project's menu in the sidebar itself (ADR 0046).
    const sidebar = inject(SidebarService);
    effect(() => {
      const detail = this.project.hasValue() ? this.project.value() : undefined;
      if (detail) {
        sidebar.setTitle(projectMenuScope(this.router, detail.id), detail.name);
      }
    });
  }

  /** Route parameters. */
  readonly projectId = input.required<string>();
  readonly mrId = input.required<string>();
  /** Query parameter: history page, from 1. */
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly issuePanels: readonly {
    readonly label: string;
    readonly count: keyof Pick<
      AnalysisSummary,
      'codeNewIssues' | 'codeExistingIssues' | 'fixedIssues'
    >;
    readonly queryParams: Record<string, string | boolean>;
  }[] = [
    {
      label: 'New issues',
      count: 'codeNewIssues',
      queryParams: { tab: 'findings', newOnly: true },
    },
    { label: 'Existing issues', count: 'codeExistingIssues', queryParams: { tab: 'findings' } },
    { label: 'Fixed issues', count: 'fixedIssues', queryParams: { tab: 'fixed' } },
  ];

  protected readonly project = this.service.project(this.projectId);
  protected readonly mergeRequest = this.service.mergeRequest(this.projectId, this.mrId);
  private readonly tabTitle = pageTitle(this.mergeRequest, (mr) => [
    `MR #${mr.id}${mr.title ? ': ' + mr.title : ''}`,
    this.project.hasValue() ? this.project.value().name : null,
  ]);
  protected readonly trackByAnalysisId = (_: number, a: AnalysisSummary) => a.id;

  protected readonly history = createInfiniteList(
    (page) => this.service.mergeRequestHistory(this.projectId, this.mrId, page),
    {
      resetKey: computed(() => `${this.projectId()}:${this.mrId()}`),
    },
  );
  protected readonly trend = this.service.mergeRequestTrend(this.projectId, this.mrId);

  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);

  protected readonly trendColumns = computed(() =>
    trendColumns(this.projectId(), this.trend.value() ?? [], this.locale),
  );

  /** Line coverage of the runs that uploaded coverage, oldest first. */
  protected readonly coveragePoints = computed(() =>
    coverageLinePoints(this.projectId(), this.trend.value() ?? [], this.locale, this.percent),
  );

  protected readonly formatPercent = (value: number) => this.percent.transform(value);

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
