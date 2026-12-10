import { DatePipe, formatDate } from '@angular/common';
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
import { PagerComponent } from '../../../../components/pager/pager.component';
import { AnalysisSummary, SEVERITIES } from '../../../../models/analysis.model';
import { ColumnDatum, LineDatum, SEVERITY_SERIES } from '../../../../models/chart.model';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { SidebarService } from '../../../../services/sidebar.service';
import { projectMenuScope } from '../../project-menus';
import { ProjectsService } from '../../services/projects.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';

/**
 * `/projects/:projectId/merge-requests/:mrId?page=<n>`: summary, severity trend, and runs
 * history of a single merge/pull request.
 */
@Component({
  selector: 'app-merge-request-page',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    RouterLink,
    ColumnChartComponent,
    LineChartComponent,
    GateBadgeComponent,
    IconComponent,
    PagerComponent,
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
  protected readonly history = this.service.mergeRequestHistory(
    this.projectId,
    this.mrId,
    this.page,
  );
  protected readonly trend = this.service.mergeRequestTrend(this.projectId, this.mrId);

  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);

  protected readonly trendColumns = computed((): ColumnDatum[] =>
    (this.trend.value() ?? []).map(({ analysis, severities }) => ({
      key: analysis.id,
      label: formatDate(analysis.createdAt, 'MMM d', this.locale),
      title: `${formatDate(analysis.createdAt, 'medium', this.locale)} · ${analysis.commitSha.slice(0, 7)}`,
      note: `Quality gate ${analysis.gate === 'Passed' ? '✓ passed' : '✕ failed'} · ${analysis.codeNewIssues} new, ${analysis.fixedIssues} fixed`,
      values: Object.fromEntries(severities.map((s) => [s.severity, s.count])),
      link: ['/analyses', analysis.id],
    })),
  );

  /** Line coverage of the runs that uploaded coverage, oldest first. */
  protected readonly coveragePoints = computed((): LineDatum[] =>
    (this.trend.value() ?? []).flatMap(({ analysis }) => {
      const coverage = analysis.coverage;
      if (coverage?.linePercent == null) return [];
      const branches = this.percent.transform(coverage.branchPercent);
      return [
        {
          key: analysis.id,
          label: formatDate(analysis.createdAt, 'MMM d', this.locale),
          title: `${formatDate(analysis.createdAt, 'medium', this.locale)} · ${analysis.commitSha.slice(0, 7)}`,
          value: coverage.linePercent,
          note: `${coverage.coveredLines.toLocaleString('en-US')} of ${coverage.coverableLines.toLocaleString('en-US')} lines${coverage.branchPercent == null ? '' : ` · ${branches} of branches`}`,
          link: ['/analyses', analysis.id],
        },
      ];
    }),
  );

  protected readonly formatPercent = (value: number) => this.percent.transform(value);

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
