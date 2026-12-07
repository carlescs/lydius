import { DatePipe, formatDate } from '@angular/common';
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
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { AnalysisSummary, SEVERITIES } from '../../../../models/analysis.model';
import { ColumnDatum, SEVERITY_SERIES } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';

/**
 * `/projects/:projectId?branch=<name>&allBranches=true&page=<n>`: the analyses tab of a project,
 * with the latest analysis of a branch, its issues over the latest analyses and the branch's history.
 */
@Component({
  selector: 'app-project-page',
  imports: [
    DatePipe,
    RouterLink,
    ColumnChartComponent,
    GateBadgeComponent,
    PagerComponent,
    ShortShaPipe,
    ProjectHeaderComponent,
  ],
  templateUrl: './project-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);
  private readonly locale = inject(LOCALE_ID);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: branch name. Defaults to the main branch. */
  readonly branch = input<string | undefined>();
  /** Query parameter: show branches outside the project's active day window. */
  readonly allBranches = input(false, { transform: booleanAttribute });
  /** Query parameter: history page, from 1. */
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  /** The latest analysis's issue counts; each opens that analysis's issues, filtered to match. */
  protected readonly issuePanels: readonly {
    readonly label: string;
    readonly count: keyof Pick<AnalysisSummary, 'newIssues' | 'existingIssues' | 'fixedIssues'>;
    readonly queryParams: Record<string, string | boolean>;
  }[] = [
    { label: 'New issues', count: 'newIssues', queryParams: { newOnly: true } },
    { label: 'Existing issues', count: 'existingIssues', queryParams: {} },
    { label: 'Fixed issues', count: 'fixedIssues', queryParams: { tab: 'fixed' } },
  ];

  protected readonly project = this.service.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });

  protected readonly selectedBranch = computed(() => {
    const branches = this.project.value()?.branches ?? [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly history = this.service.branchHistory(
    computed(() => this.selectedBranch()?.id),
    this.page,
  );

  protected readonly trend = this.service.branchTrend(computed(() => this.selectedBranch()?.id));

  /** Most severe at the bottom of each column. */
  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);

  protected readonly trendColumns = computed((): ColumnDatum[] =>
    (this.trend.value() ?? []).map(({ analysis, severities }) => ({
      key: analysis.id,
      label: formatDate(analysis.createdAt, 'MMM d', this.locale),
      title: `${formatDate(analysis.createdAt, 'medium', this.locale)} · ${analysis.commitSha.slice(0, 7)}`,
      note: `Quality gate ${analysis.gate === 'Passed' ? '✓ passed' : '✕ failed'} · ${analysis.newIssues} new, ${analysis.fixedIssues} fixed`,
      values: Object.fromEntries(severities.map((s) => [s.severity, s.count])),
      link: ['/analyses', analysis.id],
    })),
  );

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
