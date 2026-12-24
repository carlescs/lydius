import { formatDate, PercentPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  LOCALE_ID,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ColumnChartComponent } from '../../../../components/charts/column-chart/column-chart.component';
import { compactNumber } from '../../../../components/charts/chart-scale';
import { LineChartComponent } from '../../../../components/charts/line-chart/line-chart.component';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import {
  AnalysisSummary,
  PagedResult,
  SEVERITIES,
  Severity,
} from '../../../../models/analysis.model';
import {
  BarPart,
  ChartSeries,
  ColumnDatum,
  LineDatum,
  severityParts,
} from '../../../../models/chart.model';
import { PageSlideDirective } from '../../../../directives/page-slide.directive';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { DialogService } from '../../../../services/dialog.service';
import { feedProjects } from '../../models/feed-projects';
import {
  DEFAULT_FEED_SCOPE,
  FeedScope,
  OVERVIEW_RANGES,
  OverviewDay,
  ProjectHealth,
  SeverityCount,
  VulnerabilityFeedItem,
} from '../../models/overview.model';
import { OverviewService } from '../../services/overview.service';
import { GridPanel, normalizeLayout } from '../../models/panel-layout';
import { PanelGridComponent } from '../panel-grid/panel-grid.component';
import { PickerProject, ProjectPickerComponent } from '../project-picker/project-picker.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { DotPagerComponent } from '../../../../components/dot-pager/dot-pager.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { WhenPipe } from '../../../../pipes/when.pipe';

const DEFAULT_DAYS = 30;
const PROJECTS_PAGE_SIZE = 8;

/** What a finding counts as (ADR 0057, 0077). */
type Category = 'code' | 'code-smells' | 'hotspots' | 'advisories';
const CATEGORY_NOUNS: Readonly<Record<Category, string>> = {
  code: 'code issues',
  'code-smells': 'code smells',
  hotspots: 'security hotspots',
  advisories: 'vulnerabilities',
};

/** What the projects table sorts by; `status` is failing first, then most severe. */
type ProjectSort = 'status' | Category | 'coverage';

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

function mergeSeverities(
  ...lists: readonly (readonly SeverityCount[] | undefined)[]
): SeverityCount[] {
  const bySeverity = new Map<Severity, number>();
  for (const list of lists) {
    if (!list) continue;
    for (const item of list) {
      bySeverity.set(item.severity, (bySeverity.get(item.severity) ?? 0) + item.count);
    }
  }
  return SEVERITIES.filter((s) => (bySeverity.get(s) ?? 0) > 0).map((severity) => ({
    severity,
    count: bySeverity.get(severity)!,
  }));
}

/** What is open of one kind in a project's latest main-branch analysis. */
interface ProjectGateMetric {
  readonly id: Category;
  readonly label: string;
  readonly tab: 'findings' | 'code-smells' | 'hotspots' | 'advisories';
  readonly open: number;
  readonly newCount: number;
  readonly parts: BarPart[];
}

function projectGateMetric(
  id: ProjectGateMetric['id'],
  label: string,
  tab: ProjectGateMetric['tab'],
  counts: readonly SeverityCount[] | undefined,
  newCount: number,
): ProjectGateMetric {
  const list = counts ?? [];
  const open = total(list);
  return {
    id,
    label,
    tab,
    open,
    newCount,
    parts: severityParts(list),
  };
}

/**
 * `/?days=30`: the status of every project at a glance (ADR 0078), in panels each user can move,
 * resize and hide (ADR 0080). By default, top to bottom: headline numbers (gates, and what is open
 * of each kind by severity), a row per project (gate, open counts and coverage), how the open counts
 * and the scans evolve over the chosen range, then the latest analyses next to a feed of the newest
 * advisories: all of them, or only those open on the main branches (ADR 0065). Each figure shows
 * once. The full, filterable list is `/projects`.
 */
@Component({
  selector: 'app-home-page',
  imports: [
    WhenPipe,
    CoveragePercentPipe,
    SkeletonComponent,
    LoadErrorComponent,
    PageSlideDirective,
    PercentPipe,
    RouterLink,
    ColumnChartComponent,
    DotPagerComponent,
    GateBadgeComponent,
    IconComponent,
    LineChartComponent,
    PanelGridComponent,
    ProjectPickerComponent,
    SegmentedBarComponent,
    SeverityBadgeComponent,
    ShortShaPipe,
  ],
  templateUrl: './home-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePageComponent {
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly auth = inject(AuthService);
  private readonly dialogs = inject(DialogService);
  protected readonly isAdmin = this.auth.isAdmin;

  /** Query parameter: the trend's range in days, one of `OVERVIEW_RANGES`. */
  readonly days = input(DEFAULT_DAYS, {
    transform: (v: unknown) => OVERVIEW_RANGES.find((d) => String(d) === String(v)) ?? DEFAULT_DAYS,
  });

  protected readonly ranges = OVERVIEW_RANGES;
  protected readonly gateSeries = GATE_SERIES;
  protected readonly format = compactNumber;
  protected readonly projectPage = signal(0);
  /** What the "Open over time" chart shows. */
  protected readonly trendOf = signal<Category>('code');
  protected readonly trendLabel = computed(() => CATEGORY_NOUNS[this.trendOf()]);
  protected readonly sort = signal<ProjectSort>('status');
  /** Columns shared by the table's header and rows. */
  protected readonly cols = 'gap-x-5 @2xl:grid-cols-[minmax(0,2.2fr)_repeat(5,minmax(0,1fr))]';
  protected readonly columns: readonly { key: ProjectSort; label: string }[] = [
    { key: 'status', label: 'Project, failing first' },
    { key: 'code', label: 'Code issues' },
    { key: 'code-smells', label: 'Code smells' },
    { key: 'hotspots', label: 'Hotspots' },
    { key: 'advisories', label: 'Vulnerabilities' },
    { key: 'coverage', label: 'Coverage' },
  ];
  /** The projects shown, sorted; coverage goes lowest first, with projects without it last. */
  private readonly rows = computed(() => {
    const hidden = new Set(this.hiddenProjects());
    const rows = (this.view()?.projectGates ?? []).filter((r) => !hidden.has(r.project.id));
    const key = this.sort();
    if (key === 'status') return rows;
    const value = (r: (typeof rows)[number]) =>
      key === 'coverage'
        ? -(r.analysis?.coverage?.linePercent ?? 101)
        : (r.metrics.find((m) => m.id === key)?.open ?? -1);
    return [...rows].sort((a, b) => value(b) - value(a));
  });
  protected readonly projectPageCount = computed(() =>
    Math.max(1, Math.ceil(this.rows().length / PROJECTS_PAGE_SIZE)),
  );
  protected readonly pagedProjects = computed(() => {
    const list = this.rows();
    const page = Math.min(
      this.projectPage(),
      Math.max(0, Math.ceil(list.length / PROJECTS_PAGE_SIZE) - 1),
    );
    return list.slice(page * PROJECTS_PAGE_SIZE, (page + 1) * PROJECTS_PAGE_SIZE);
  });
  private readonly overviewService = inject(OverviewService);
  protected readonly overview = this.overviewService.overview(this.days);
  /** Which advisories the vulnerability feed lists: all of them, or those affecting the projects. */
  protected readonly feedScope = signal<FeedScope>(DEFAULT_FEED_SCOPE);
  protected readonly feedScopes: readonly { readonly scope: FeedScope; readonly label: string }[] =
    [
      { scope: 'all', label: 'All advisories' },
      { scope: 'projects', label: 'Affecting my projects' },
    ];
  /** The feed's page, from 0; a new scope starts at the first one. */
  protected readonly feedPage = linkedSignal({ source: this.feedScope, computation: () => 0 });
  protected readonly feed = this.overviewService.vulnerabilities(
    this.feedScope,
    computed(() => this.feedPage() + 1),
  );
  /** The scope's last loaded page: stays on screen, with its pager, while another one loads. */
  protected readonly feedView = linkedSignal<
    { scope: FeedScope; value: PagedResult<VulnerabilityFeedItem> | undefined },
    PagedResult<VulnerabilityFeedItem> | undefined
  >({
    source: () => ({
      scope: this.feedScope(),
      value: this.feed.hasValue() ? this.feed.value() : undefined,
    }),
    computation: ({ scope, value }, previous) =>
      value ?? (previous?.source.scope === scope ? previous.value : undefined),
  });
  protected readonly projectsOf = (item: VulnerabilityFeedItem) => feedProjects(item.affected);
  protected readonly feedPageCount = computed(() => {
    const view = this.feedView();
    return view ? Math.max(1, Math.ceil(view.total / view.pageSize)) : 1;
  });
  /** The user's pick while it is being saved; then their saved list. */
  private readonly hiddenDraft = signal<readonly string[] | undefined>(undefined);
  private pendingSaves = 0;
  private saving: Promise<unknown> = Promise.resolve();
  /** Projects the user hid from the projects table, saved for them on the server. */
  protected readonly hiddenProjects = computed(
    () => this.hiddenDraft() ?? this.auth.user()?.overview.hiddenProjects ?? [],
  );
  protected readonly hiddenSaveFailed = signal(false);

  protected readonly signedIn = computed(() => this.auth.user() !== null);
  private readonly savedLayout = computed(() => normalizeLayout(this.auth.user()?.overview.layout));
  /** The layout being edited; undefined outside edit mode. */
  protected readonly draft = signal<readonly GridPanel[] | undefined>(undefined);
  protected readonly editing = computed(() => this.draft() !== undefined);
  protected readonly layout = computed(() => this.draft() ?? this.savedLayout());
  protected readonly layoutSaving = signal(false);
  protected readonly layoutSaveFailed = signal(false);
  /** Whether a panel that follows the trend range is shown. */
  protected readonly hasTrends = computed(() =>
    this.layout().some((p) => !p.hidden && (p.id === 'open-trend' || p.id === 'scans')),
  );

  protected readonly view = computed(() => {
    if (!this.overview.hasValue()) return undefined;
    const overview = this.overview.value();
    const projects = overview.projects;
    const projectGates = projects
      .map((project) => {
        const analysis = project.latestMainAnalysis ?? null;
        if (!analysis) {
          return {
            project,
            analysis: null,
            failed: false,
            open: 0,
            severeCount: 0,
            metrics: [] as readonly ProjectGateMetric[],
          };
        }
        const combined = mergeSeverities(
          project.severities,
          project.codeSmellSeverities,
          project.hotspotSeverities,
          project.advisorySeverities,
        );
        const metrics: readonly ProjectGateMetric[] = [
          projectGateMetric(
            'code',
            'Code issues',
            'findings',
            project.severities,
            analysis.codeNewIssues,
          ),
          projectGateMetric(
            'code-smells',
            'Code smells',
            'code-smells',
            project.codeSmellSeverities,
            analysis.codeSmellNewIssues ?? 0,
          ),
          projectGateMetric(
            'hotspots',
            'Security hotspots',
            'hotspots',
            project.hotspotSeverities,
            analysis.hotspotNewIssues ?? 0,
          ),
          projectGateMetric(
            'advisories',
            'Vulnerabilities',
            'advisories',
            project.advisorySeverities,
            analysis.advisoryNewIssues,
          ),
        ];
        return {
          project,
          analysis,
          failed: analysis.gate === 'Failed',
          open: total(combined),
          severeCount: severe(combined),
          metrics,
        };
      })
      .sort(
        (a, b) =>
          (b.failed ? 1 : 0) - (a.failed ? 1 : 0) ||
          (b.analysis ? 1 : 0) - (a.analysis ? 1 : 0) ||
          b.severeCount - a.severeCount ||
          b.open - a.open ||
          a.project.name.localeCompare(b.project.name),
      );
    const analyzed = projects.filter((p) => p.latestMainAnalysis).length;
    const failing = projectGates.filter((p) => p.failed).length;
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

    const all = (pick: (p: ProjectHealth) => readonly SeverityCount[] | undefined) =>
      mergeSeverities(...projects.map(pick));
    const added = (pick: (a: AnalysisSummary) => number | undefined) =>
      projects.reduce(
        (n, p) => n + (p.latestMainAnalysis ? (pick(p.latestMainAnalysis) ?? 0) : 0),
        0,
      );
    const tile = (
      key: Category,
      label: string,
      short: string,
      list: SeverityCount[],
      newCount: number,
    ) => ({
      key,
      label,
      short,
      open: total(list),
      severe: severe(list),
      newCount,
      parts: severityParts(list),
    });
    const tiles = [
      tile(
        'code',
        'Code issues',
        'Issues',
        all((p) => p.severities),
        added((a) => a.codeNewIssues),
      ),
      tile(
        'code-smells',
        'Code smells',
        'Smells',
        all((p) => p.codeSmellSeverities),
        added((a) => a.codeSmellNewIssues),
      ),
      tile(
        'hotspots',
        'Security hotspots',
        'Hotspots',
        all((p) => p.hotspotSeverities),
        added((a) => a.hotspotNewIssues),
      ),
      tile(
        'advisories',
        'Vulnerabilities',
        'Vulnerabilities',
        all((p) => p.advisorySeverities),
        added((a) => a.advisoryNewIssues),
      ),
    ];
    const scans = overview.trend.reduce((sum, d) => sum + d.passedAnalyses + d.failedAnalyses, 0);
    const failedScans = overview.trend.reduce((sum, d) => sum + d.failedAnalyses, 0);

    const pickable: PickerProject[] = projects
      .map((p) => ({ id: p.id, name: p.name }))
      .sort((a, b) => a.name.localeCompare(b.name));
    const day = (date: string, pattern: string) =>
      formatDate(date.includes('T') ? date : `${date}T00:00:00Z`, pattern, this.locale, 'UTC');
    const line = (value: (d: OverviewDay) => number): LineDatum[] =>
      overview.trend.map((d) => ({
        key: d.date,
        label: day(d.date, 'MMM d'),
        title: day(d.date, 'EEE, MMM d, y'),
        value: value(d),
      }));
    const openTrend: Record<Category, LineDatum[]> = {
      code: line((d) => d.openIssues),
      'code-smells': line((d) => d.openCodeSmells ?? 0),
      hotspots: line((d) => d.openHotspots ?? 0),
      advisories: line((d) => d.openAdvisories ?? 0),
    };
    const scansPerDay: ColumnDatum[] = overview.trend.map((d) => ({
      key: d.date,
      label: day(d.date, 'MMM d'),
      title: day(d.date, 'EEE, MMM d, y'),
      values: { passed: d.passedAnalyses, failed: d.failedAnalyses },
    }));

    return {
      overview,
      tiles,
      projectCount: projects.length,
      analyzed,
      passing,
      failing,
      unanalyzed,
      gateParts,
      projectGates,
      scans,
      failedScans,
      scanPassRate: scans > 0 ? (scans - failedScans) / scans : undefined,
      pickable,
      openTrend,
      scansPerDay,
    };
  });

  constructor() {
    // The feed can shrink under the open page (a live update): go back to its last page.
    effect(() => {
      if (this.feed.hasValue() && this.feedPage() >= this.feedPageCount()) {
        this.feedPage.set(this.feedPageCount() - 1);
      }
    });
  }

  protected sortBy(key: ProjectSort): void {
    this.sort.set(key);
    this.projectPage.set(0);
  }

  protected ariaSort(key: ProjectSort): 'ascending' | 'descending' | null {
    if (key !== this.sort() || key === 'status') return null;
    return key === 'coverage' ? 'ascending' : 'descending';
  }

  protected selectFeedScope(scope: FeedScope): void {
    this.feedScope.set(scope);
  }

  protected selectRange(days: number): void {
    void this.router.navigate([], {
      queryParams: { days: days === DEFAULT_DAYS ? null : days },
      queryParamsHandling: 'merge',
    });
  }

  /**
   * Shows the user's pick at once and saves it for them. Saves run one after another, so the last
   * pick is the one kept; when one fails, the table goes back to what is saved.
   */
  protected setHiddenProjects(hidden: readonly string[]): void {
    this.hiddenDraft.set(hidden);
    this.projectPage.set(0);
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

  /** The chart fills its panel: rows of 160px with gaps of 24px, less the card's padding and heading. */
  protected chartHeight(panel: GridPanel): number {
    return Math.max(120, panel.h * 184 - 158);
  }

  protected customize(): void {
    this.draft.set(this.savedLayout());
  }

  protected stopEditing(): void {
    this.draft.set(undefined);
    this.layoutSaveFailed.set(false);
  }

  protected saveLayout(): Promise<void> {
    return this.storeLayout(this.layout());
  }

  protected async resetLayout(): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: 'Reset the overview?',
      message: 'Every panel goes back to its default place and size.',
      confirmLabel: 'Reset to default',
    });
    if (confirmed) await this.storeLayout([]);
  }

  /** Saves the layout for the user and leaves edit mode; when it fails, the draft stays to try again. */
  private async storeLayout(layout: readonly GridPanel[]): Promise<void> {
    this.layoutSaving.set(true);
    this.layoutSaveFailed.set(false);
    try {
      await this.auth.setOverviewLayout(layout);
      this.stopEditing();
    } catch {
      this.layoutSaveFailed.set(true);
    } finally {
      this.layoutSaving.set(false);
    }
  }
}
