import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { Params, Router, RouterLink } from '@angular/router';
import { SegmentedBarComponent } from '../../../../components/charts/segmented-bar/segmented-bar.component';
import { GateVerdictComponent } from '../../../../components/gate-verdict/gate-verdict.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { IssueTypePanelsComponent } from '../../../../components/issue-type-panels/issue-type-panels.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import {
  blockingCount,
  blockingSpansCategories,
  blockingTab,
  hasBlockingIssues,
  SEVERITIES,
  Severity,
} from '../../../../models/analysis.model';
import { severityParts } from '../../../../models/chart.model';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { DismissedCountsPipe } from '../../../../pipes/dismissed-counts.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { COVERAGE_SORTS, CoverageFilter, CoverageSort } from '../../models/coverage.model';
import {
  blockingParam,
  CODE_KINDS,
  codeSmellOf,
  FindingCategory,
  hotspotOf,
  kindsOf,
  DismissedFilter,
  FindingFilter,
  listQueryParams,
  toBlocking,
  toFindingGroupBy,
  toFindingSort,
} from '../../models/finding.model';
import { AnalysesService } from '../../services/analyses.service';
import {
  ARCHITECTURE_SORTS,
  ArchitectureTabComponent,
} from '../architecture-tab/architecture-tab.component';
import {
  ArchitectureFilter,
  ArchitectureLevel,
  ArchitectureTypeSort,
  ArchitectureView,
} from '../../models/architecture.model';
import { CoverageTabComponent } from '../coverage-tab/coverage-tab.component';
import { FindingsFiltersComponent } from '../findings-filters/findings-filters.component';
import { FindingsTableComponent } from '../findings-table/findings-table.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { CopyButtonComponent } from '../../../../components/copy-button/copy-button.component';
import { pageTitle } from '../../../../services/page-title';
import { AuthService } from '../../../../services/auth.service';
import { ToastService } from '../../../../services/toast.service';
import {
  ExcludePathsDialogComponent,
  ExcludePathsDialogData,
} from '../exclude-paths-dialog/exclude-paths-dialog.component';
import { WhenPipe } from '../../../../pipes/when.pipe';
import { CodeHostPipe } from '../../../../pipes/code-host.pipe';
import { nameProjectMenu } from '../../../projects/project-menus';

const toSeverity = (value: unknown): Severity | undefined => SEVERITIES.find((s) => s === value);
const toCoverageSort = (value: unknown): CoverageSort =>
  COVERAGE_SORTS.find((s) => s.value === value)?.value ?? 'Uncovered';
const toArchitectureSort = (value: unknown): ArchitectureTypeSort =>
  ARCHITECTURE_SORTS.find((s) => s.value === value)?.value ?? 'Coupling';
const toArchitectureView = (value: unknown): ArchitectureView | undefined =>
  value === 'map' || value === 'main-sequence' || value === 'treemap' ? value : undefined;
const toArchitectureLevel = (value: unknown): ArchitectureLevel | undefined =>
  value === 'types' ? value : undefined;
const toCategory = (value: unknown): FindingCategory | undefined =>
  value === 'code' || value === 'code-smells' || value === 'hotspots' || value === 'advisories'
    ? value
    : undefined;
const toDismissed = (value: unknown): DismissedFilter | undefined =>
  value === 'show' || value === 'only' ? value : undefined;

type AnalysisTab =
  'findings' | 'code-smells' | 'hotspots' | 'advisories' | 'fixed' | 'coverage' | 'architecture';

const CATEGORY_NOUNS: Readonly<Record<FindingCategory, string>> = {
  code: 'code issues',
  'code-smells': 'code smells',
  hotspots: 'security hotspots',
  advisories: 'advisories',
};

/** The category a list tab shows. */
const categoryOf = (tab: AnalysisTab): FindingCategory =>
  tab === 'code-smells' || tab === 'hotspots' || tab === 'advisories' ? tab : 'code';

/**
 * `/projects/:projectId/analyses/:analysisId?severity=High&ruleId=…&newOnly=true&dismissed=show&page=2`: an analysis and its
 * findings. Code issues and dependency advisories are listed apart: `?tab=advisories` shows the advisories
 * (ADR 0057), and is where the page opens when the analysis has advisories but no code issues. Dismissed ones are hidden by default, and only those dismissed from this analysis's own
 * findings are listed. The filter lives in the query string so filtered views can be linked and reloaded. `?tab=fixed&page=2` shows instead the baseline's findings that this analysis fixed,
 * and `?tab=coverage&file=…&newOnly=true&sort=Coverage&page=2` its code coverage (ADR 0051).
 */
@Component({
  selector: 'app-analysis-page',
  imports: [
    CopyButtonComponent,
    CodeHostPipe,
    WhenPipe,
    SkeletonComponent,
    LoadErrorComponent,
    PageErrorComponent,
    RouterLink,
    GateVerdictComponent,
    IconComponent,
    IssueTypePanelsComponent,
    PageHeaderComponent,
    SegmentedBarComponent,
    ShortShaPipe,
    CoveragePercentPipe,
    DismissedCountsPipe,
    CoverageTabComponent,
    ArchitectureTabComponent,
    FindingsFiltersComponent,
    FindingsTableComponent,
  ],
  templateUrl: './analysis-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AnalysisPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(AnalysesService);
  private readonly dialog = inject(Dialog);
  private readonly toasts = inject(ToastService);
  protected readonly isAdmin = inject(AuthService).isAdmin;

  /** Route parameter. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  /** Query parameters. */
  readonly severity = input(undefined, { transform: toSeverity });
  readonly ruleId = input<string | undefined>();
  readonly newOnly = input(false, { transform: booleanAttribute });
  readonly existingOnly = input(false, { transform: booleanAttribute });
  /** On the fixed tab, only the fixed issues of one category, as its panel counts them. */
  readonly category = input(undefined, { transform: toCategory });
  /** `show` or `only`; dismissed findings are hidden when missing. */
  readonly dismissed = input(undefined, { transform: toDismissed });
  /**
   * Only the issues failing the gate (ADR 0070). When missing, a failed analysis opens on them unless another filter
   * is set; `false` turns that off.
   */
  readonly blocking = input(undefined, { transform: toBlocking });
  /** Text search, order (`?order=location` or `rule`) and group by (ADR 0058); `auto` groups long lists by rule group. */
  readonly q = input<string | undefined>();
  readonly order = input(undefined, { transform: toFindingSort });
  readonly groupBy = input('auto', { transform: toFindingGroupBy });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });
  /** Query parameter; the findings when missing or unknown. */
  readonly tab = input<string | undefined>();
  /** Query parameters of the coverage and architecture tabs. */
  readonly file = input<string | undefined>();
  readonly sort = input('Uncovered', { transform: toCoverageSort });
  readonly language = input<string | undefined>();
  readonly archSort = input('Coupling', { transform: toArchitectureSort });
  /** The architecture diagrams' state (ADR 0071): diagram, graph level, selected node, only cycles. */
  readonly view = input(undefined, { transform: toArchitectureView });
  readonly level = input(undefined, { transform: toArchitectureLevel });
  readonly node = input<string | undefined>();
  readonly cycles = input(false, { transform: booleanAttribute });

  protected readonly tabs: readonly { readonly id: AnalysisTab; readonly label: string }[] = [
    { id: 'findings', label: 'Findings' },
    { id: 'code-smells', label: 'Code smells' },
    { id: 'hotspots', label: 'Security hotspots' },
    { id: 'advisories', label: 'Advisories' },
    { id: 'fixed', label: 'Fixed' },
    { id: 'coverage', label: 'Coverage' },
    { id: 'architecture', label: 'Architecture' },
  ];
  /**
   * The tab without `?tab=`: where the blocking issues are when the gate failed, else code smells, hotspots or
   * advisories when there are no code issues.
   */
  protected readonly defaultTab = computed<AnalysisTab>(() => {
    const a = this.detail.hasValue() ? this.detail.value().analysis : null;
    if (a && hasBlockingIssues(a)) return blockingTab(a);
    if (a && a.codeNewIssues + a.codeExistingIssues === 0) {
      if ((a.codeSmellNewIssues ?? 0) + (a.codeSmellExistingIssues ?? 0) > 0) return 'code-smells';
      if ((a.hotspotNewIssues ?? 0) + (a.hotspotExistingIssues ?? 0) > 0) return 'hotspots';
      if (a.advisoryNewIssues + a.advisoryExistingIssues > 0) return 'advisories';
    }
    return 'findings';
  });
  protected readonly currentTab = computed<AnalysisTab>(() => {
    const tab = this.tab();
    return tab === 'findings' ||
      tab === 'code-smells' ||
      tab === 'hotspots' ||
      tab === 'fixed' ||
      tab === 'coverage' ||
      tab === 'advisories' ||
      tab === 'architecture'
      ? tab
      : this.defaultTab();
  });

  protected readonly coverageFilter = computed<CoverageFilter>(() => ({
    file: this.file() || undefined,
    newOnly: this.newOnly(),
    sort: this.sort(),
    page: this.page(),
  }));

  protected readonly architectureFilter = computed<ArchitectureFilter>(() => ({
    q: this.q() || undefined,
    language: this.language() || undefined,
    sort: this.archSort(),
    page: this.page(),
    view: this.view(),
    level: this.level(),
    node: this.node() || undefined,
    cycles: this.cycles() || undefined,
  }));

  /** The analysis, once loaded. */
  protected readonly analysis = computed(() =>
    this.detail.hasValue() ? this.detail.value().analysis : null,
  );

  /** How many issues fail the gate, when one condition failed; null otherwise (ADR 0070). */
  protected readonly blockingCount = computed(() => {
    const a = this.analysis();
    return a && hasBlockingIssues(a) ? blockingCount(a) : null;
  });

  /** The query string of the list of blocking issues; null when the analysis has none to list. */
  protected readonly blockingParams = computed<Params | null>(() => {
    const a = this.analysis();
    return a && hasBlockingIssues(a) ? { ...this.tabParams(blockingTab(a)), blocking: true } : null;
  });

  /**
   * Whether the list shows only the blocking issues: as `?blocking=` says, else by default on a failed analysis's
   * blocking tab when nothing else filters the list.
   */
  private readonly showBlocking = computed(() => {
    const explicit = this.blocking();
    if (explicit !== undefined) return explicit;
    const a = this.analysis();
    return (
      !!a &&
      hasBlockingIssues(a) &&
      this.currentTab() === blockingTab(a) &&
      !(
        this.severity() ||
        this.ruleId() ||
        this.newOnly() ||
        this.existingOnly() ||
        this.dismissed() ||
        this.q()
      )
    );
  });

  /**
   * Whether the list shows blocking issues from several categories: then the tab's own category does not narrow it,
   * so it lists all the issues the gate counted.
   */
  protected readonly allCategories = computed(() => {
    const a = this.analysis();
    return (
      !!a && this.showBlocking() && this.currentTab() === 'findings' && blockingSpansCategories(a)
    );
  });

  protected readonly filter = computed<FindingFilter>(() => {
    const category = categoryOf(this.currentTab());
    const all = this.allCategories();
    return {
      kinds: all ? undefined : kindsOf(category),
      hotspot: all ? undefined : hotspotOf(category),
      codeSmell: all ? undefined : codeSmellOf(category),
      blocking: this.showBlocking(),
      severity: this.severity(),
      ruleId: this.ruleId() || undefined,
      newOnly: this.newOnly(),
      existingOnly: this.existingOnly(),
      dismissed: this.dismissed(),
      q: this.q() || undefined,
      sort: this.order(),
      // Dismissed findings are a list of their own, left flat.
      groupBy: this.dismissed() === 'only' ? 'none' : this.groupBy(),
      page: this.page(),
    };
  });

  protected readonly detail = this.service.analysis(this.analysisId);
  private readonly projectMenuName = nameProjectMenu(() => {
    const d = this.detail.hasValue() ? this.detail.value() : undefined;
    return d && { id: d.projectId, name: d.projectName };
  });
  private readonly tabTitle = pageTitle(this.detail, (d) => [
    `Analysis ${d.analysis.commitSha.slice(0, 7)}`,
    d.projectName,
  ]);
  // Each tab loads only while it is shown.
  private readonly findingsEnabled = computed(
    () =>
      !!(this.tab() || this.detail.hasValue()) &&
      (this.currentTab() === 'findings' ||
        this.currentTab() === 'code-smells' ||
        this.currentTab() === 'hotspots' ||
        this.currentTab() === 'advisories'),
  );
  protected readonly findings = createInfiniteList(
    (page) =>
      this.service.findings(
        computed(() => (this.findingsEnabled() ? this.analysisId() : undefined)),
        computed(() => ({ ...this.filter(), page: page() })),
      ),
    {
      enabled: this.findingsEnabled,
      resetKey: computed(() =>
        JSON.stringify({
          id: this.analysisId(),
          tab: this.currentTab(),
          severity: this.severity(),
          ruleId: this.ruleId(),
          newOnly: this.newOnly(),
          existingOnly: this.existingOnly(),
          dismissed: this.dismissed(),
          blocking: this.showBlocking(),
          q: this.q(),
          order: this.order(),
          groupBy: this.groupBy(),
        }),
      ),
    },
  );

  private readonly fixedEnabled = computed(
    () =>
      this.currentTab() === 'fixed' &&
      this.detail.hasValue() &&
      !!this.detail.value().analysis.baselineAnalysisId,
  );
  protected readonly fixed = createInfiniteList(
    (page) =>
      this.service.fixed(
        computed(() => (this.fixedEnabled() ? this.analysisId() : undefined)),
        page,
        this.category,
      ),
    {
      enabled: this.fixedEnabled,
      resetKey: computed(() => `${this.analysisId()}:${this.currentTab()}:${this.category()}`),
    },
  );

  protected readonly isFiltered = computed(() => {
    const f = this.filter();
    return !!(
      f.q ||
      f.severity ||
      f.ruleId ||
      f.newOnly ||
      f.existingOnly ||
      f.dismissed ||
      f.blocking
    );
  });

  /** The analysis's findings by severity, whatever the filter (from the facets). */
  protected readonly severityParts = computed(() => {
    const latest = this.findings.latest();
    return latest ? severityParts(latest.facets.severities) : [];
  });

  /** Turns off the blocking issues for links that show a whole count (ADR 0070). */
  protected readonly wholeList = computed<Params>(() =>
    this.blockingParams() ? { blocking: false } : {},
  );

  /** The fixed issues' category, in words; null when the tab lists all of them. */
  protected readonly fixedCategory = computed(() => {
    const category = this.category();
    return category ? CATEGORY_NOUNS[category] : null;
  });

  /** The query string of `tab`, with nothing else but `extra`: the default tab has none. */
  protected tabParams(tab: AnalysisTab, extra: Params = {}): Params {
    return { tab: tab === this.defaultTab() ? null : tab, ...extra };
  }

  /** The findings list's filter as query parameters, for the finding pages it links to. */
  protected readonly listParams = computed<Params>(() => {
    const filter = this.filter();
    return {
      tab: this.currentTab() === 'findings' ? null : this.currentTab(),
      severity: filter.severity ?? null,
      ruleId: filter.ruleId ?? null,
      newOnly: filter.newOnly ? true : null,
      existingOnly: filter.existingOnly ? true : null,
      dismissed: filter.dismissed ?? null,
      blocking: blockingParam(filter.blocking, this.blocking() === false),
      ...listQueryParams({ ...filter, groupBy: this.groupBy() }),
    };
  });

  protected applyFilter(change: Partial<FindingFilter>): void {
    const next = { ...this.filter(), ...change, page: 1 };
    void this.router.navigate([], {
      queryParams: {
        tab: this.currentTab() === this.defaultTab() ? null : this.currentTab(),
        severity: next.severity ?? null,
        ruleId: next.ruleId ?? null,
        newOnly: next.newOnly ? true : null,
        existingOnly: next.existingOnly ? true : null,
        dismissed: next.dismissed ?? null,
        // Kept as set, so that turning the blocking issues off sticks (ADR 0070).
        blocking: blockingParam(next.blocking, next.blocking === false && this.analysisFailed()),
        ...listQueryParams({ ...next, groupBy: change.groupBy ?? this.groupBy() }),
        page: null,
      },
    });
  }

  private analysisFailed(): boolean {
    const a = this.analysis();
    return !!a && hasBlockingIssues(a);
  }

  /** The severity bar filters to the part selected, or back to every severity when it is selected again. */
  protected selectSeverity(key: string): void {
    const severity = toSeverity(key);
    this.applyFilter({ severity: severity === this.filter().severity ? undefined : severity });
  }

  protected applyCoverageFilter(change: Partial<CoverageFilter>): void {
    const next = { ...this.coverageFilter(), ...change };
    void this.router.navigate([], {
      queryParams: {
        tab: 'coverage',
        file: next.file ?? null,
        newOnly: next.newOnly ? true : null,
        sort: next.sort === 'Uncovered' ? null : next.sort,
        page: null,
      },
    });
  }

  protected applyArchitectureFilter(change: Partial<ArchitectureFilter>): void {
    const next = { ...this.architectureFilter(), ...change };
    void this.router.navigate([], {
      queryParams: {
        tab: 'architecture',
        q: next.q ?? null,
        language: next.language ?? null,
        archSort: next.sort === 'Coupling' ? null : next.sort,
        page: next.page > 1 ? next.page : null,
        view: next.view && next.view !== 'graph' ? next.view : null,
        level: next.level && next.level !== 'modules' ? next.level : null,
        node: next.node ?? null,
        cycles: next.cycles ? true : null,
      },
      // Selecting nodes one after another should not fill the history.
      replaceUrl: Object.keys(change).every((key) => key === 'node'),
    });
  }

  /** Offers the folders holding most of the list's findings, to leave out of the project's analysis (ADR 0060). */
  protected excludeFolders(): void {
    const ref = this.dialog.open<readonly string[], ExcludePathsDialogData>(
      ExcludePathsDialogComponent,
      {
        data: {
          projectId: this.projectId(),
          analysisId: this.analysisId(),
          kinds: this.filter().kinds ?? CODE_KINDS,
        },
        ariaLabelledBy: 'exclude-paths-title',
      },
    );
    ref.closed.subscribe((added) => {
      if (added?.length) {
        this.toasts.show(
          `${added.join(', ')} left out of the analysis from the next scan. Change it in the project's settings.`,
        );
      }
    });
  }

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
