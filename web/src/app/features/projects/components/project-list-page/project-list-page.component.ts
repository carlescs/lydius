import { formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { SparklineComponent } from '../../../../components/charts/sparkline/sparkline.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import {
  ActiveFilter,
  ToolbarOption,
} from '../../../../components/list-toolbar/list-toolbar.model';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { BarPart, severityParts } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ProjectSummary, ProjectTrendPoint } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { WhenPipe } from '../../../../pipes/when.pipe';

export type ProjectStatusFilter = 'all' | 'failed' | 'passed' | 'unanalyzed';
export type ProjectSort = 'status' | 'issues' | 'severe' | 'recent' | 'name';

const VALID_STATUSES: readonly ProjectStatusFilter[] = ['all', 'failed', 'passed', 'unanalyzed'];
const VALID_SORTS: readonly ProjectSort[] = ['status', 'issues', 'severe', 'recent', 'name'];

interface ProjectRow {
  readonly project: ProjectSummary;
  readonly status: Exclude<ProjectStatusFilter, 'all'>;
  readonly open: number;
  readonly critical: number;
  readonly high: number;
  readonly severe: number;
  readonly severities: readonly { readonly severity: Severity; readonly count: number }[];
  readonly severityParts: readonly BarPart[];
  readonly trend: readonly ProjectTrendPoint[];
  readonly trendValues: readonly number[];
  readonly trendDelta: number | undefined;
  readonly activeBranches: number;
  readonly activeMrs: number;
}

function countOf(
  severities: readonly { readonly severity: Severity; readonly count: number }[],
  severity: Severity,
): number {
  return severities.find((s) => s.severity === severity)?.count ?? 0;
}

/** Failed projects first, those without an analysis last. */
const STATUS_RANK: Readonly<Record<ProjectRow['status'], number>> = {
  failed: 0,
  passed: 1,
  unanalyzed: 2,
};

function statusOf(latest: { readonly gate: string } | null | undefined): ProjectRow['status'] {
  if (!latest) return 'unanalyzed';
  return latest.gate === 'Failed' ? 'failed' : 'passed';
}

/**
 * `/projects`: every project with its gate, open issues and main-branch trend, filtered and sorted
 * from the query string. The charts across projects are on the overview (`/`); admins manage
 * projects under `/settings/projects`.
 */
@Component({
  selector: 'app-project-list-page',
  imports: [
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    RouterLink,
    GateBadgeComponent,
    IconComponent,
    ListToolbarComponent,
    SegmentedBarComponent,
    ShortShaPipe,
    SparklineComponent,
  ],
  templateUrl: './project-list-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectListPageComponent {
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);

  protected readonly projects = inject(ProjectsService).projects();
  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly severities = SEVERITIES;
  protected readonly sorts: readonly ToolbarOption[] = [
    { value: 'status', label: 'Gate status' },
    { value: 'issues', label: 'Most open issues' },
    { value: 'severe', label: 'Critical & high' },
    { value: 'recent', label: 'Recently analyzed' },
    { value: 'name', label: 'Name (A–Z)' },
  ];

  /** Query parameters bound from the router (ADR 0006). */
  readonly status = input<ProjectStatusFilter, unknown>('all', {
    transform: (v) =>
      VALID_STATUSES.includes(v as ProjectStatusFilter) ? (v as ProjectStatusFilter) : 'all',
  });
  readonly severity = input<Severity | undefined, unknown>(undefined, {
    transform: (v) => (SEVERITIES.includes(v as Severity) ? (v as Severity) : undefined),
  });
  readonly sort = input<ProjectSort, unknown>('status', {
    transform: (v) => (VALID_SORTS.includes(v as ProjectSort) ? (v as ProjectSort) : 'status'),
  });
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });

  protected readonly view = computed(() => {
    const items = this.projects.value();
    const rows: ProjectRow[] = items.map((project) => {
      const latest = project.latestMainAnalysis;
      const status = statusOf(latest);
      const open = latest ? latest.codeNewIssues + latest.codeExistingIssues : 0;
      const severities = project.severities ?? [];
      const critical = countOf(severities, 'Critical');
      const high = countOf(severities, 'High');
      const trend = project.mainTrend ?? [];
      const trendValues = trend.map((t) => t.openIssues);
      const trendDelta =
        trend.length >= 2
          ? trend[trend.length - 1].openIssues - trend[trend.length - 2].openIssues
          : undefined;
      return {
        project,
        status,
        open,
        critical,
        high,
        severe: critical + high,
        severities,
        severityParts: severityParts(severities),
        trend,
        trendValues,
        trendDelta,
        activeBranches: project.activeBranchCount ?? project.branchCount,
        activeMrs: project.activeMergeRequestCount ?? 0,
      };
    });

    const count = (status: ProjectRow['status']) => rows.filter((r) => r.status === status).length;

    const activeStatus = this.status();
    const activeSeverity = this.severity();
    const activeSort = this.sort();
    const search = this.q().trim().toLowerCase();

    const filtered = rows
      .filter((r) => activeStatus === 'all' || r.status === activeStatus)
      .filter((r) => !activeSeverity || countOf(r.severities, activeSeverity) > 0)
      .filter(
        (r) =>
          !search ||
          r.project.name.toLowerCase().includes(search) ||
          (r.project.repoUrl?.toLowerCase().includes(search) ?? false),
      )
      .sort((a, b) => {
        switch (activeSort) {
          case 'issues':
            return (
              b.open - a.open || b.severe - a.severe || a.project.name.localeCompare(b.project.name)
            );
          case 'severe':
            return (
              b.critical - a.critical ||
              b.high - a.high ||
              b.open - a.open ||
              a.project.name.localeCompare(b.project.name)
            );
          case 'recent': {
            const ta = a.project.latestMainAnalysis?.createdAt ?? '';
            const tb = b.project.latestMainAnalysis?.createdAt ?? '';
            return tb.localeCompare(ta) || a.project.name.localeCompare(b.project.name);
          }
          case 'name':
            return a.project.name.localeCompare(b.project.name);
          case 'status':
          default:
            return (
              STATUS_RANK[a.status] - STATUS_RANK[b.status] ||
              a.project.name.localeCompare(b.project.name)
            );
        }
      });

    const hasFilters = activeStatus !== 'all' || !!activeSeverity || search.length > 0;

    return {
      filtered,
      total: rows.length,
      passing: count('passed'),
      failing: count('failed'),
      unanalyzed: count('unanalyzed'),
      hasFilters,
    };
  });

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => {
    const labels = { failed: 'Failing', passed: 'Passing', unanalyzed: 'Not analyzed' } as const;
    const status = this.status();
    return [
      ...(this.q().trim() ? [{ key: 'q', label: `“${this.q().trim()}”` }] : []),
      ...(status !== 'all' ? [{ key: 'status', label: labels[status] }] : []),
      ...(this.severity()
        ? [{ key: 'severity', label: `Has ${this.severity()!.toLowerCase()}` }]
        : []),
    ];
  });

  protected readonly summary = computed(() => {
    const v = this.view();
    const noun = v.total === 1 ? 'project' : 'projects';
    return v.hasFilters ? `${v.filtered.length} of ${v.total} ${noun}` : `${v.total} ${noun}`;
  });

  protected removeFilter(key: string): void {
    void this.router.navigate([], {
      queryParams: { [key]: null },
      queryParamsHandling: 'merge',
    });
  }

  protected reload(): void {
    this.projects.reload();
  }

  protected setStatus(value: string): void {
    const status = VALID_STATUSES.includes(value as ProjectStatusFilter)
      ? (value as ProjectStatusFilter)
      : 'all';
    void this.router.navigate([], {
      queryParams: { status: status === 'all' ? null : status },
      queryParamsHandling: 'merge',
    });
  }

  protected setSeverity(severity: string): void {
    void this.router.navigate([], {
      queryParams: { severity: severity || null },
      queryParamsHandling: 'merge',
    });
  }

  protected setSort(sort: string): void {
    void this.router.navigate([], {
      queryParams: { sort: sort === 'status' ? null : sort },
      queryParamsHandling: 'merge',
    });
  }

  protected setSearch(q: string): void {
    const trimmed = q.trim();
    void this.router.navigate([], {
      queryParams: { q: trimmed ? trimmed : null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { status: null, severity: null, q: null },
      queryParamsHandling: 'merge',
    });
  }

  protected trendPointTitle(point: ProjectTrendPoint): string {
    const day = formatDate(point.createdAt, 'MMM d, y', this.locale);
    return `${day} · ${point.gate} · ${point.openIssues} open (${point.newIssues} new, ${point.fixedIssues} fixed)`;
  }

  protected trendSummary(row: ProjectRow): string {
    const { trend } = row;
    if (trend.length === 0) return `No main trend for ${row.project.name}`;
    const latest = trend[trend.length - 1].openIssues;
    const first = trend[0].openIssues;
    return `${row.project.name}: ${latest} open issues across last ${trend.length} main analyses (from ${first} to ${latest})`;
  }

  protected gateHistoryLabel(row: ProjectRow): string {
    const passed = row.trend.filter((t) => t.gate === 'Passed').length;
    const failed = row.trend.length - passed;
    return `Last ${row.trend.length} main analyses for ${row.project.name}: ${passed} passed, ${failed} failed`;
  }
}
