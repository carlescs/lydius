import { DatePipe, formatDate, PercentPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { SparklineComponent } from '../../../../components/charts/sparkline/sparkline.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import {
  BarPart,
  ColumnDatum,
  SEVERITY_SERIES,
  severityParts,
} from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { FindingKind } from '../../../analyses/models/finding.model';
import { ProjectSummary, ProjectTrendPoint } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';

export type ProjectStatusFilter = 'all' | 'failed' | 'passed' | 'unanalyzed';
export type ProjectSort = 'status' | 'issues' | 'severe' | 'recent' | 'name';

const VALID_STATUSES: readonly ProjectStatusFilter[] = ['all', 'failed', 'passed', 'unanalyzed'];
const VALID_SORTS: readonly ProjectSort[] = ['status', 'issues', 'severe', 'recent', 'name'];

const KIND_LABELS: Readonly<Record<FindingKind, string>> = {
  Sast: 'Code (SAST)',
  Sca: 'Dependencies',
  Secret: 'Secrets',
};

const MAX_CHART_PROJECTS = 20;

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

function statusRank(status: ProjectRow['status']): number {
  return status === 'failed' ? 0 : status === 'passed' ? 1 : 2;
}

/**
 * `/projects`: every project with gate indicators, severity and kind distributions,
 * per-project main-branch trends, and filtering/sorting. Admins manage projects under
 * `/settings/projects`.
 */
@Component({
  selector: 'app-project-list-page',
  imports: [
    DatePipe,
    PercentPipe,
    RouterLink,
    ColumnChartComponent,
    GateBadgeComponent,
    IconComponent,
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
  protected readonly format = compactNumber;
  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);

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
      const status: ProjectRow['status'] = !latest
        ? 'unanalyzed'
        : latest.gate === 'Failed'
          ? 'failed'
          : 'passed';
      const open = latest ? latest.newIssues + latest.existingIssues : 0;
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

    const total = rows.length;
    const passing = rows.filter((r) => r.status === 'passed').length;
    const failing = rows.filter((r) => r.status === 'failed').length;
    const unanalyzed = rows.filter((r) => r.status === 'unanalyzed').length;
    const analyzed = passing + failing;
    const clean = rows.filter((r) => r.status !== 'unanalyzed' && r.open === 0).length;
    const passRate = analyzed > 0 ? passing / analyzed : undefined;

    const gateParts: BarPart[] = [
      { key: 'passed', label: 'Passed', value: passing, fill: 'bg-success', ink: 'text-white' },
      { key: 'failed', label: 'Failed', value: failing, fill: 'bg-danger', ink: 'text-white' },
      {
        key: 'unanalyzed',
        label: 'Not analyzed',
        value: unanalyzed,
        fill: 'bg-fg-muted/35',
        ink: 'text-fg',
      },
    ];

    const totalOpen = rows.reduce((sum, r) => sum + r.open, 0);
    const totalNew = rows.reduce(
      (sum, r) => sum + (r.project.latestMainAnalysis?.newIssues ?? 0),
      0,
    );
    const totalFixed = rows.reduce(
      (sum, r) => sum + (r.project.latestMainAnalysis?.fixedIssues ?? 0),
      0,
    );

    const totalSeverities = SEVERITIES.map((sev) => ({
      severity: sev,
      count: rows.reduce((sum, r) => sum + countOf(r.severities, sev), 0),
    })).filter((s) => s.count > 0);
    const totalCritical = countOf(totalSeverities, 'Critical');
    const totalHigh = countOf(totalSeverities, 'High');
    const totalSevere = totalCritical + totalHigh;
    const hasSeverityBreakdown = totalSeverities.length > 0;

    const kindTotals = (Object.keys(KIND_LABELS) as FindingKind[]).map((kind) => ({
      kind,
      label: KIND_LABELS[kind],
      count: rows.reduce(
        (sum, r) => sum + (r.project.kinds?.find((k) => k.kind === kind)?.count ?? 0),
        0,
      ),
    }));
    const kindMax = Math.max(1, ...kindTotals.map((k) => k.count));
    const kinds = kindTotals.map((k) => ({ ...k, share: k.count / kindMax }));
    const hasKindBreakdown = kindTotals.some((k) => k.count > 0);

    const activeBranches = rows.reduce((sum, r) => sum + r.activeBranches, 0);
    const totalBranches = rows.reduce((sum, r) => sum + r.project.branchCount, 0);
    const activeMrs = rows.reduce((sum, r) => sum + r.activeMrs, 0);

    const analyzedWithIssues = rows
      .filter((r) => r.status !== 'unanalyzed')
      .sort(
        (a, b) =>
          b.open - a.open || b.severe - a.severe || a.project.name.localeCompare(b.project.name),
      );
    const chartRows = analyzedWithIssues.slice(0, MAX_CHART_PROJECTS);
    const chartTruncatedCount = Math.max(0, analyzedWithIssues.length - chartRows.length);
    const openByProjectColumns: ColumnDatum[] = chartRows.map((r) => {
      const latest = r.project.latestMainAnalysis!;
      return {
        key: r.project.id,
        label: r.project.name.length > 14 ? `${r.project.name.slice(0, 13)}…` : r.project.name,
        title: r.project.name,
        note: `Quality gate ${latest.gate === 'Passed' ? '✓ passed' : '✕ failed'} · ${latest.newIssues} new, ${latest.fixedIssues} fixed`,
        values: Object.fromEntries(r.severities.map((s) => [s.severity, s.count])),
        link: ['/projects', r.project.id],
      };
    });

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
              statusRank(a.status) - statusRank(b.status) ||
              a.project.name.localeCompare(b.project.name)
            );
        }
      });

    const hasFilters = activeStatus !== 'all' || !!activeSeverity || search.length > 0;

    return {
      rows,
      filtered,
      total,
      passing,
      failing,
      unanalyzed,
      analyzed,
      clean,
      passRate,
      gateParts,
      totalOpen,
      totalNew,
      totalFixed,
      totalCritical,
      totalHigh,
      totalSevere,
      allSeverityParts: severityParts(totalSeverities),
      hasSeverityBreakdown,
      kinds,
      hasKindBreakdown,
      activeBranches,
      totalBranches,
      activeMrs,
      openByProjectColumns,
      chartTruncatedCount,
      hasFilters,
    };
  });

  protected reload(): void {
    this.projects.reload();
  }

  protected setStatus(status: ProjectStatusFilter): void {
    void this.router.navigate([], {
      queryParams: { status: status === 'all' ? null : status },
      queryParamsHandling: 'merge',
    });
  }

  protected toggleSeverity(key: string): void {
    const next = this.severity() === key ? null : key;
    void this.router.navigate([], {
      queryParams: { severity: next },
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
