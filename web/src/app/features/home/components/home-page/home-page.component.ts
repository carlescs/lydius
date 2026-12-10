import { DatePipe, formatDate, PercentPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import {
  BarPart,
  ChartSeries,
  ColumnDatum,
  LineDatum,
  severityParts,
} from '../../../../models/chart.model';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ServerInfoService } from '../../../../services/server-info.service';
import { FindingKind } from '../../../analyses/models/finding.model';
import { ProjectsService } from '../../../projects/services/projects.service';
import { OVERVIEW_RANGES, ProjectHealth, SeverityCount } from '../../models/overview.model';
import { OverviewService } from '../../services/overview.service';
import { OpenIssuesPanelComponent } from '../open-issues-panel/open-issues-panel.component';
import { PickerProject, ProjectPickerComponent } from '../project-picker/project-picker.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';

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

function total(severities: readonly SeverityCount[]): number {
  return severities.reduce((sum, s) => sum + s.count, 0);
}

function severe(severities: readonly SeverityCount[]): number {
  return severities
    .filter((s) => s.severity === 'Critical' || s.severity === 'High')
    .reduce((sum, s) => sum + s.count, 0);
}

function advisoriesOf(project: ProjectHealth): number {
  return total(project.advisorySeverities ?? []);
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
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    PercentPipe,
    RouterLink,
    ColumnChartComponent,
    GateBadgeComponent,
    LineChartComponent,
    OpenIssuesPanelComponent,
    ProjectPickerComponent,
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
  private readonly auth = inject(AuthService);
  protected readonly isAdmin = this.auth.isAdmin;

  /** Query parameter: the trend's range in days, one of `OVERVIEW_RANGES`. */
  readonly days = input(DEFAULT_DAYS, {
    transform: (v: unknown) => OVERVIEW_RANGES.find((d) => String(d) === String(v)) ?? DEFAULT_DAYS,
  });

  protected readonly ranges = OVERVIEW_RANGES;
  protected readonly gateSeries = GATE_SERIES;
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

  /** The user's pick while it is being saved; then their saved list. */
  private readonly hiddenDraft = signal<readonly string[] | undefined>(undefined);
  private pendingSaves = 0;
  private saving: Promise<unknown> = Promise.resolve();
  /** Projects the user hid from the "open issues by project" panel, saved for them on the server. */
  protected readonly hiddenProjects = computed(
    () => this.hiddenDraft() ?? this.auth.user()?.overview.hiddenProjects ?? [],
  );
  protected readonly hiddenSaveFailed = signal(false);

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
    const newIssues = projects.reduce(
      (sum, p) => sum + (p.latestMainAnalysis?.codeNewIssues ?? 0),
      0,
    );
    const advisories = overview.advisorySeverities ?? [];
    const advisoryCount = total(advisories);
    const advisorySevere = severe(advisories);
    const newAdvisories = projects.reduce(
      (sum, p) => sum + (p.latestMainAnalysis?.advisoryNewIssues ?? 0),
      0,
    );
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

    const pickable: PickerProject[] = projects
      .map((p) => ({ id: p.id, name: p.name }))
      .sort((a, b) => a.name.localeCompare(b.name));
    const hidden = new Set(this.hiddenProjects());
    const shownProjects = projects
      .filter((p) => !hidden.has(p.id))
      .sort(
        (a, b) =>
          openOf(b) - openOf(a) ||
          severe(b.severities) - severe(a.severities) ||
          Number(!!b.latestMainAnalysis) - Number(!!a.latestMainAnalysis) ||
          a.name.localeCompare(b.name),
      );
    const shownAdvisoryProjects = projects
      .filter((p) => !hidden.has(p.id))
      .sort(
        (a, b) =>
          severe(b.advisorySeverities ?? []) - severe(a.advisorySeverities ?? []) ||
          advisoriesOf(b) - advisoriesOf(a) ||
          Number(!!b.latestMainAnalysis) - Number(!!a.latestMainAnalysis) ||
          a.name.localeCompare(b.name),
      );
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
      advisoryCount,
      advisorySevere,
      newAdvisories,
      fixedIssues,
      scans,
      failedScans,
      scanPassRate: scans > 0 ? (scans - failedScans) / scans : undefined,
      severityParts: severityParts(overview.severities),
      kinds,
      pickable,
      shownProjects,
      shownAdvisoryProjects,
      advisorySeverityParts: severityParts(advisories),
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

  /**
   * Shows the user's pick at once and saves it for them. Saves run one after another, so the last
   * pick is the one kept; when one fails, the panel goes back to what is saved.
   */
  protected setHiddenProjects(hidden: readonly string[]): void {
    this.hiddenDraft.set(hidden);
    this.hiddenSaveFailed.set(false);
    if (!this.auth.user()) return;
    this.pendingSaves++;
    this.saving = this.saving
      .then(() => this.auth.setHiddenOverviewProjects(hidden))
      .then(
        () => this.hiddenSaveFailed.set(false),
        () => this.hiddenSaveFailed.set(true),
      )
      .finally(() => {
        if (--this.pendingSaves === 0) this.hiddenDraft.set(undefined);
      });
  }

  /** A severity of the breakdown opens the projects that have issues of that severity. */
  protected openSeverity(severity: string): void {
    void this.router.navigate(['/projects'], { queryParams: { severity } });
  }
}
