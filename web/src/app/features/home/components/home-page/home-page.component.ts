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
import { ChartSeries, ColumnDatum, LineDatum, severityParts } from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ServerInfoService } from '../../../../services/server-info.service';
import { FindingKind } from '../../../analyses/models/finding.model';
import { OVERVIEW_RANGES, ProjectHealth, SeverityCount } from '../../models/overview.model';
import { OverviewService } from '../../services/overview.service';

const DEFAULT_DAYS = 30;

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

/** Failing projects first, then passing ones, then those never analyzed; by name within each. */
function statusRank(project: ProjectHealth): number {
  const gate = project.latestMainAnalysis?.gate;
  return gate === 'Failed' ? 0 : gate === 'Passed' ? 1 : 2;
}

function total(severities: readonly SeverityCount[]): number {
  return severities.reduce((sum, s) => sum + s.count, 0);
}

/**
 * `/?days=30`: the status of every project at a glance: quality gates, open issues by severity
 * and kind, their trend over the chosen range, scans per day and the latest analyses (ADR 0028).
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
  protected readonly format = compactNumber;
  protected readonly overview = inject(OverviewService).overview(this.days);

  protected readonly status = computed(() => {
    if (this.serverInfo.isLoading()) {
      return { kind: 'loading', text: 'Connecting to server…' } as const;
    }
    const info = this.serverInfo.hasValue() ? this.serverInfo.value() : undefined;
    return info
      ? ({ kind: 'online', text: `${info.name} ${info.version}` } as const)
      : ({ kind: 'offline', text: 'Server unreachable' } as const);
  });

  protected readonly view = computed(() => {
    if (!this.overview.hasValue()) return undefined;
    const overview = this.overview.value();
    const projects = [...overview.projects]
      .sort((a, b) => statusRank(a) - statusRank(b) || a.name.localeCompare(b.name))
      .map((project) => ({
        project,
        open: total(project.severities),
        parts: severityParts(project.severities),
      }));
    const analyzed = projects.filter((p) => p.project.latestMainAnalysis).length;
    const failing = projects.filter((p) => statusRank(p.project) === 0).length;
    const open = total(overview.severities);
    const severe = overview.severities
      .filter((s) => s.severity === 'Critical' || s.severity === 'High')
      .reduce((sum, s) => sum + s.count, 0);
    const scans = overview.trend.reduce((sum, d) => sum + d.passedAnalyses + d.failedAnalyses, 0);
    const failedScans = overview.trend.reduce((sum, d) => sum + d.failedAnalyses, 0);
    const kindMax = Math.max(1, ...overview.kinds.map((k) => k.count));
    const kinds = (Object.keys(KIND_LABELS) as FindingKind[]).map((kind) => {
      const count = overview.kinds.find((k) => k.kind === kind)?.count ?? 0;
      return { kind, label: KIND_LABELS[kind], count, share: count / kindMax };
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
      projects,
      analyzed,
      failing,
      passing: analyzed - failing,
      open,
      severe,
      scans,
      failedScans,
      severityParts: severityParts(overview.severities),
      kinds,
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
}
