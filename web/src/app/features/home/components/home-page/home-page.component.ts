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
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { SEVERITIES } from '../../../../models/analysis.model';
import {
  BarPart,
  ChartSeries,
  ColumnDatum,
  LineDatum,
  SEVERITY_SERIES,
  severityParts,
} from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ServerInfoService } from '../../../../services/server-info.service';
import { FindingKind } from '../../../analyses/models/finding.model';
import { ProjectsService } from '../../../projects/services/projects.service';
import { OVERVIEW_RANGES, ProjectHealth, SeverityCount } from '../../models/overview.model';
import { OverviewService } from '../../services/overview.service';

const DEFAULT_DAYS = 30;

/** Projects in the "open issues by project" chart; the rest are left out, fewest issues first. */
const MAX_CHART_PROJECTS = 20;

const KIND_LABELS: Readonly<Record<FindingKind, string>> = {
  Sast: 'Code (SAST)',
  Sca: 'Dependencies',
  Secret: 'Secrets',
};

/** Gate results as chart series: failed first, so failures stand on the baseline. */
const GATE_SERIES: readonly ChartSeries[] = [
  { key: 'failed', label: 'Failed', fill: 'fill-danger', swatch: 'bg-danger' },
  { key: 'passed', label: 'Passed', fill: 'fill-success', swatch: 'bg-success' },
];

function total(severities: readonly SeverityCount[]): number {
  return severities.reduce((sum, s) => sum + s.count, 0);
}

function severe(severities: readonly SeverityCount[]): number {
  return severities
    .filter((s) => s.severity === 'Critical' || s.severity === 'High')
    .reduce((sum, s) => sum + s.count, 0);
}

function openOf(project: ProjectHealth): number {
  return total(project.severities);
}

/**
 * `/?days=30`: the status of every project at a glance. Top to bottom: headline numbers (gates,
 * open issues, scans, active branches), where the open issues are (by project, severity and kind),
 * how they and the scans evolve over the chosen range, then what needs attention now: the failing
 * gates and the latest analyses (ADR 0028). The full, filterable list is `/projects`.
 */
@Component({
  selector: 'app-home-page',
  imports: [
    DatePipe,
    PercentPipe,
    RouterLink,
    ColumnChartComponent,
    GateBadgeComponent,
    LineChartComponent,
    SegmentedBarComponent,
    ShortShaPipe,
  ],
  templateUrl: './home-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePageComponent {
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly serverInfo = inject(ServerInfoService).info;
  protected readonly isAdmin = inject(AuthService).isAdmin;

  /** Query parameter: the trend's range in days, one of `OVERVIEW_RANGES`. */
  readonly days = input(DEFAULT_DAYS, {
    transform: (v: unknown) => OVERVIEW_RANGES.find((d) => String(d) === String(v)) ?? DEFAULT_DAYS,
  });

  protected readonly ranges = OVERVIEW_RANGES;
  protected readonly gateSeries = GATE_SERIES;
  protected readonly severitySeries = SEVERITIES.map((s) => SEVERITY_SERIES[s]);
  protected readonly format = compactNumber;
  protected readonly overview = inject(OverviewService).overview(this.days);
  /** Only for the branches and merge requests in use, which the overview leaves out. */
  private readonly projects = inject(ProjectsService).projects();

  protected readonly status = computed(() => {
    if (this.serverInfo.isLoading()) {
      return { kind: 'loading', text: 'Connecting to server…' } as const;
    }
    const info = this.serverInfo.hasValue() ? this.serverInfo.value() : undefined;
    return info
      ? ({ kind: 'online', text: `${info.name} ${info.version}` } as const)
      : ({ kind: 'offline', text: 'Server unreachable' } as const);
  });

  /** Branches and merge requests in use across projects; undefined until the projects load. */
  protected readonly footprint = computed(() => {
    if (this.projects.error() || this.projects.isLoading()) return undefined;
    const items = this.projects.value();
    return {
      active: items.reduce((sum, p) => sum + (p.activeBranchCount ?? p.branchCount), 0),
      total: items.reduce((sum, p) => sum + p.branchCount, 0),
      mergeRequests: items.reduce((sum, p) => sum + (p.activeMergeRequestCount ?? 0), 0),
    };
  });

  protected readonly view = computed(() => {
    if (!this.overview.hasValue()) return undefined;
    const overview = this.overview.value();
    const projects = overview.projects;
    const failingProjects = projects
      .filter((p) => p.latestMainAnalysis?.gate === 'Failed')
      .map((project) => ({
        project,
        analysis: project.latestMainAnalysis!,
        open: openOf(project),
        parts: severityParts(project.severities),
      }))
      .sort(
        (a, b) =>
          severe(b.project.severities) - severe(a.project.severities) ||
          b.open - a.open ||
          a.project.name.localeCompare(b.project.name),
      );
    const analyzed = projects.filter((p) => p.latestMainAnalysis).length;
    const failing = failingProjects.length;
    const passing = analyzed - failing;
    const unanalyzed = projects.length - analyzed;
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

    const open = total(overview.severities);
    const severeCount = severe(overview.severities);
    const newIssues = projects.reduce((sum, p) => sum + (p.latestMainAnalysis?.newIssues ?? 0), 0);
    const fixedIssues = projects.reduce(
      (sum, p) => sum + (p.latestMainAnalysis?.fixedIssues ?? 0),
      0,
    );

    const scans = overview.trend.reduce((sum, d) => sum + d.passedAnalyses + d.failedAnalyses, 0);
    const failedScans = overview.trend.reduce((sum, d) => sum + d.failedAnalyses, 0);

    const kindMax = Math.max(1, ...overview.kinds.map((k) => k.count));
    const kinds = (Object.keys(KIND_LABELS) as FindingKind[]).map((kind) => {
      const count = overview.kinds.find((k) => k.kind === kind)?.count ?? 0;
      return { kind, label: KIND_LABELS[kind], count, share: count / kindMax };
    });

    const withIssues = projects
      .filter((p) => p.latestMainAnalysis && openOf(p) > 0)
      .sort(
        (a, b) =>
          openOf(b) - openOf(a) ||
          severe(b.severities) - severe(a.severities) ||
          a.name.localeCompare(b.name),
      );
    const chartProjects = withIssues.slice(0, MAX_CHART_PROJECTS);
    const openByProject: ColumnDatum[] = chartProjects.map((p) => {
      const latest = p.latestMainAnalysis!;
      return {
        key: p.id,
        label: p.name.length > 14 ? `${p.name.slice(0, 13)}…` : p.name,
        title: p.name,
        note: `Quality gate ${latest.gate === 'Passed' ? '✓ passed' : '✕ failed'} · ${latest.newIssues} new, ${latest.fixedIssues} fixed`,
        values: Object.fromEntries(p.severities.map((s) => [s.severity, s.count])),
        link: ['/projects', p.id],
      };
    });

    const day = (date: string, pattern: string) =>
      formatDate(date.includes('T') ? date : `${date}T00:00:00Z`, pattern, this.locale, 'UTC');
    const openTrend: LineDatum[] = overview.trend.map((d) => ({
      key: d.date,
      label: day(d.date, 'MMM d'),
      title: day(d.date, 'EEE, MMM d, y'),
      value: d.openIssues,
    }));
    const scansPerDay: ColumnDatum[] = overview.trend.map((d) => ({
      key: d.date,
      label: day(d.date, 'MMM d'),
      title: day(d.date, 'EEE, MMM d, y'),
      values: { passed: d.passedAnalyses, failed: d.failedAnalyses },
    }));

    return {
      overview,
      projectCount: projects.length,
      analyzed,
      passing,
      failing,
      unanalyzed,
      gateParts,
      failingProjects,
      open,
      severe: severeCount,
      newIssues,
      fixedIssues,
      scans,
      failedScans,
      scanPassRate: scans > 0 ? (scans - failedScans) / scans : undefined,
      severityParts: severityParts(overview.severities),
      kinds,
      openByProject,
      chartTruncated: withIssues.length > chartProjects.length,
      openTrend,
      scansPerDay,
    };
  });

  protected selectRange(days: number): void {
    void this.router.navigate([], {
      queryParams: { days: days === DEFAULT_DAYS ? null : days },
      queryParamsHandling: 'merge',
    });
  }

  /** A severity of the breakdown opens the projects that have issues of that severity. */
  protected openSeverity(severity: string): void {
    void this.router.navigate(['/projects'], { queryParams: { severity } });
  }
}
