import { ScrollingModule } from '@angular/cdk/scrolling';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  LOCALE_ID,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { GateVerdictComponent } from '../../../../components/gate-verdict/gate-verdict.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { IssueTypePanelsComponent } from '../../../../components/issue-type-panels/issue-type-panels.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { AnalysisSummary, hasBlockingIssues, SEVERITIES } from '../../../../models/analysis.model';
import { SEVERITY_SERIES } from '../../../../models/chart.model';
import { coverageLinePoints, trendColumns } from '../../../../models/trend-charts';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { DismissedCountsPipe } from '../../../../pipes/dismissed-counts.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { SidebarService } from '../../../../services/sidebar.service';
import { FindingFilter } from '../../../analyses/models/finding.model';
import { AnalysesService } from '../../../analyses/services/analyses.service';
import { projectMenuScope } from '../../project-menus';
import { ProjectsService } from '../../services/projects.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { CodeHostPipe } from '../../../../pipes/code-host.pipe';

/** Blocking issues listed on the page; the analysis has them all. */
const BLOCKING_SHOWN = 10;

/**
 * `/projects/:projectId/merge-requests/:mrId`: the quality gate of the latest run, its counts, the issues that
 * block it, the trends, and the runs of a single merge/pull request.
 */
@Component({
  selector: 'app-merge-request-page',
  imports: [
    CodeHostPipe,
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    PageErrorComponent,
    ProjectLoadErrorComponent,
    RouterLink,
    ScrollingModule,
    ColumnChartComponent,
    LineChartComponent,
    GateBadgeComponent,
    GateVerdictComponent,
    SeverityBadgeComponent,
    IconComponent,
    IssueTypePanelsComponent,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
    ShortShaPipe,
    DismissedCountsPipe,
    PageHeaderComponent,
  ],
  templateUrl: './merge-request-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MergeRequestPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);
  private readonly analyses = inject(AnalysesService);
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
  protected readonly hasBlocking = hasBlockingIssues;
  protected readonly advisories = (a: AnalysisSummary) =>
    a.advisoryNewIssues + a.advisoryExistingIssues;

  protected readonly blockingShown = BLOCKING_SHOWN;

  protected readonly project = this.service.project(this.projectId);
  protected readonly mergeRequest = this.service.mergeRequest(this.projectId, this.mrId);
  /** The issues that fail the latest run's gate, the most severe first. */
  protected readonly blockingIssues = this.analyses.findings(
    computed(() => {
      const latest = this.mergeRequest.hasValue()
        ? this.mergeRequest.value().latestAnalysis
        : undefined;
      return latest && hasBlockingIssues(latest) ? latest.id : undefined;
    }),
    signal<FindingFilter>({ blocking: true, newOnly: false, page: 1, pageSize: BLOCKING_SHOWN }),
  );
  protected readonly blockingPage = computed(() =>
    this.blockingIssues.hasValue() ? this.blockingIssues.value() : undefined,
  );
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
}
