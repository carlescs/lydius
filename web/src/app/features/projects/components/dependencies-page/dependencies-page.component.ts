import { DOCUMENT } from '@angular/common';
import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  linkedSignal,
  numberAttribute,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import {
  DependencyFilter,
  DependencySort,
  DependencyView,
  Ecosystem,
  ECOSYSTEM_LABELS,
  ECOSYSTEMS,
} from '../../models/dependency.model';
import { matches } from '../../services/dependency-graph';
import { branchLabel } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { DependencyGraphComponent } from '../dependency-graph/dependency-graph.component';
import { DependencyGridComponent } from '../dependency-grid/dependency-grid.component';
import { DependencyTreeComponent } from '../dependency-tree/dependency-tree.component';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { SearchShortcutDirective } from '../../../../directives/search-shortcut.directive';
import { pageTitle } from '../../../../services/page-title';
import { WhenPipe } from '../../../../pipes/when.pipe';

const toView = (value: unknown): DependencyView =>
  value === 'tree' || value === 'graph' ? value : 'grid';
const toSort = (value: unknown): DependencySort => (value === 'severity' ? 'severity' : 'name');
const toEcosystem = (value: unknown): Ecosystem | undefined =>
  ECOSYSTEMS.find((e) => e.toLowerCase() === String(value ?? '').toLowerCase());

/**
 * `/projects/:projectId/dependencies?branch=…&ecosystem=npm&view=tree|graph&q=…&lockfile=…&vulnerable=true&sort=severity&page=2`:
 * the dependencies tab of a project: the packages found by the latest analysis of a branch (the main branch by default), split by
 * ecosystem, as a grid, tree, or interactive graph. All page state lives in the query string, so views can be linked and reloaded.
 */
@Component({
  selector: 'app-dependencies-page',
  imports: [
    WhenPipe,
    SearchShortcutDirective,
    SkeletonComponent,
    LoadErrorComponent,
    ProjectLoadErrorComponent,
    RouterLink,
    IconComponent,
    ShortShaPipe,
    DependencyGraphComponent,
    DependencyGridComponent,
    DependencyTreeComponent,
    ProjectHeaderComponent,
  ],
  templateUrl: './dependencies-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependenciesPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly document = inject(DOCUMENT);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameters. */
  readonly branch = input<string | undefined>();
  readonly allBranches = input(false, { transform: booleanAttribute });
  readonly view = input('grid', { transform: toView });
  readonly ecosystem = input(undefined, { transform: toEcosystem });
  readonly q = input<string | undefined>();
  readonly lockfile = input<string | undefined>();
  readonly vulnerable = input(false, { transform: booleanAttribute });
  readonly sort = input('name', { transform: toSort });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  private readonly viewPanelRef = viewChild<ElementRef<HTMLDivElement>>('viewPanel');
  private readonly graphRef = viewChild(DependencyGraphComponent);
  private readonly treeRef = viewChild(DependencyTreeComponent);

  protected readonly branchLabel = branchLabel;
  protected readonly project = this.service.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });
  private readonly tabTitle = pageTitle(this.project, (p) => ['Dependencies', p.name]);

  protected readonly selectedBranch = computed(() => {
    // value() throws while the project is in an error state.
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly hiddenBranchCount = computed(() => {
    if (!this.project.hasValue()) return 0;
    const detail = this.project.value();
    return Math.max(
      0,
      (detail.totalBranchCount ?? detail.branches.length) - detail.branches.length,
    );
  });

  protected readonly showOlderToggle = computed(
    () => this.hiddenBranchCount() > 0 || this.allBranches(),
  );

  protected readonly analysis = computed(() => this.selectedBranch()?.latestAnalysis ?? undefined);
  protected readonly dependencies = this.service.dependencies(computed(() => this.analysis()?.id));

  protected readonly searchQuery = linkedSignal(() => this.q() ?? '');
  protected readonly hasSearchQuery = computed(() => this.searchQuery().trim().length > 0);
  protected readonly filterToMatches = signal(false);
  protected readonly includeDependencies = signal(false);
  protected readonly showAllLabels = signal(false);
  protected readonly isFullscreen = signal(false);
  protected readonly graphMatchCount = signal(0);
  protected readonly graphZoomPercent = signal(100);

  protected readonly filter = computed<DependencyFilter>(() => ({
    ecosystem: this.ecosystem(),
    query: this.searchQuery().trim() || undefined,
    lockfile: this.lockfile() || undefined,
    vulnerableOnly: this.vulnerable(),
  }));

  /** Structural page filters for the graph (search is handled in-place unless Filter is enabled). */
  protected readonly graphFilter = computed<DependencyFilter>(() => ({
    ecosystem: this.ecosystem(),
    lockfile: this.lockfile() || undefined,
    vulnerableOnly: this.vulnerable(),
  }));

  protected readonly items = computed(() =>
    this.dependencies.hasValue() ? this.dependencies.value().items : [],
  );

  protected readonly filtered = computed(() => {
    const filter = this.filter();
    return this.items().filter((d) => matches(d, filter));
  });

  /** The ecosystems found, with how many packages each: the tabs in the toolbar. */
  protected readonly ecosystems = computed(() =>
    ECOSYSTEMS.map((ecosystem) => ({
      ecosystem,
      label: ECOSYSTEM_LABELS[ecosystem],
      count: this.items().filter((d) => d.ecosystem === ecosystem).length,
    })).filter((e) => e.count > 0),
  );

  /** The packages of the selected ecosystem (all of them when none is). */
  private readonly inEcosystem = computed(() => {
    const ecosystem = this.ecosystem();
    return ecosystem ? this.items().filter((d) => d.ecosystem === ecosystem) : this.items();
  });

  protected readonly lockfiles = computed(() => [
    ...new Set(this.inEcosystem().map((d) => d.manifestPath)),
  ]);

  /** The tiles' counts: of the ecosystem and lockfile chosen, whatever the search and "vulnerable only" show. */
  protected readonly counts = computed(() => {
    const lockfile = this.lockfile();
    const items = lockfile
      ? this.inEcosystem().filter((d) => d.manifestPath === lockfile)
      : this.inEcosystem();
    return {
      total: items.length,
      direct: items.filter((d) => d.isDirect).length,
      vulnerable: items.filter((d) => d.advisories.length > 0).length,
    };
  });

  /** Filters other than the ecosystem, which has its own tabs. */
  protected readonly hasFilter = computed(() => {
    const f = this.filter();
    return !!f.query || !!f.lockfile || f.vulnerableOnly;
  });

  private metadataRefreshes = 0;
  private lastAnalysisId: string | undefined;
  private nativeFullscreenActive = false;
  private previousBodyOverflow: string | null = null;

  constructor() {
    const onFullscreenChange = () => {
      const panelEl = this.viewPanelRef()?.nativeElement;
      if (panelEl && this.document.fullscreenElement === panelEl) {
        this.nativeFullscreenActive = true;
        this.isFullscreen.set(true);
        this.graphRef()?.refitAfterLayoutChange();
      } else if (this.nativeFullscreenActive) {
        this.nativeFullscreenActive = false;
        this.isFullscreen.set(false);
        this.graphRef()?.refitAfterLayoutChange();
      }
    };

    const onDocumentKeydown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && this.isFullscreen() && !this.nativeFullscreenActive) {
        void this.exitFullscreen();
      }
    };

    this.document.addEventListener('fullscreenchange', onFullscreenChange);
    this.document.addEventListener('keydown', onDocumentKeydown);

    this.destroyRef.onDestroy(() => {
      this.document.removeEventListener('fullscreenchange', onFullscreenChange);
      this.document.removeEventListener('keydown', onDocumentKeydown);
      this.restoreBodyOverflow();
      const panelEl = this.viewPanelRef()?.nativeElement;
      if (
        panelEl &&
        this.document.fullscreenElement === panelEl &&
        typeof this.document.exitFullscreen === 'function'
      ) {
        void this.document.exitFullscreen().catch(() => {
          // The page is going away: failing to leave fullscreen changes nothing.
        });
      }
    });

    effect(() => {
      const view = this.view();
      const loading = this.dependencies.isLoading();
      const empty = !this.analysis() || this.items().length === 0;
      untracked(() => {
        if (this.isFullscreen() && (view !== 'graph' || (!loading && empty))) {
          void this.exitFullscreen();
        }
      });
    });

    effect((onCleanup) => {
      const id = this.analysis()?.id;
      const loading = this.dependencies.isLoading();
      const pending = this.dependencies.hasValue() && this.dependencies.value().pendingMetadata;
      untracked(() => {
        if (id !== this.lastAnalysisId) {
          this.lastAnalysisId = id;
          this.metadataRefreshes = 0;
        }
        if (loading || !pending || this.metadataRefreshes >= 3) return;
        this.metadataRefreshes++;
        const timer = setTimeout(() => this.dependencies.reload(), 2500);
        onCleanup(() => clearTimeout(timer));
      });
    });
  }

  protected selectBranch(name: string): void {
    this.navigate({ branch: name, page: null });
  }

  protected toggleAllBranches(includeAll: boolean): void {
    this.navigate({ allBranches: includeAll ? true : null });
  }

  protected setEcosystem(ecosystem: Ecosystem | undefined): void {
    // A lockfile belongs to one ecosystem, so it cannot stay selected across them.
    this.navigate({ ecosystem: ecosystem ?? null, lockfile: null, page: null });
  }

  protected setView(view: DependencyView): void {
    if (view !== 'graph' && this.isFullscreen()) {
      void this.exitFullscreen();
    }
    this.navigate({ view: view === 'grid' ? null : view });
  }

  protected setQuery(query: string): void {
    this.searchQuery.set(query);
    // Typing should not leave one history entry per key.
    this.navigate({ q: query.trim() ? query : null, page: null }, true);
  }

  protected onSearchEnter(event: Event): void {
    event.preventDefault();
    if (this.view() === 'graph') {
      this.graphRef()?.focusFirstOrNextMatch();
    }
  }

  protected setLockfile(lockfile: string): void {
    this.navigate({ lockfile: lockfile || null, page: null });
  }

  protected setVulnerableOnly(vulnerableOnly: boolean): void {
    this.navigate({ vulnerable: vulnerableOnly ? true : null, page: null });
  }

  protected setSort(sort: DependencySort): void {
    this.navigate({ sort: sort === 'name' ? null : sort, page: null });
  }

  protected goToPage(page: number): void {
    this.navigate({ page: page > 1 ? page : null });
  }

  protected clearFilters(): void {
    this.searchQuery.set('');
    this.filterToMatches.set(false);
    this.navigate({ q: null, lockfile: null, vulnerable: null, page: null });
  }

  protected collapseTreeAll(): void {
    this.treeRef()?.collapseAll();
  }

  protected stepGraphMatch(delta: number): void {
    this.graphRef()?.stepMatch(delta);
  }

  protected toggleGraphFilter(): void {
    this.filterToMatches.update((v) => !v);
  }

  protected toggleGraphDependencies(): void {
    this.includeDependencies.update((v) => !v);
  }

  protected toggleGraphLabels(): void {
    this.showAllLabels.update((v) => !v);
  }

  protected zoomGraphIn(): void {
    this.graphRef()?.zoomIn();
  }

  protected zoomGraphOut(): void {
    this.graphRef()?.zoomOut();
  }

  protected fitGraphToView(): void {
    this.graphRef()?.fitToView();
  }

  protected resetGraphLayout(): void {
    this.graphRef()?.resetLayout();
  }

  protected toggleFullscreen(): void {
    if (this.isFullscreen()) {
      void this.exitFullscreen();
    } else {
      void this.enterFullscreen();
    }
  }

  private async enterFullscreen(): Promise<void> {
    const panelEl = this.viewPanelRef()?.nativeElement;
    if (!panelEl) return;

    if (this.document.fullscreenEnabled && typeof panelEl.requestFullscreen === 'function') {
      try {
        await panelEl.requestFullscreen();
        this.nativeFullscreenActive = true;
        this.isFullscreen.set(true);
        this.graphRef()?.refitAfterLayoutChange();
        return;
      } catch {
        // Fall back to viewport-fixed fullscreen if the browser blocks native fullscreen.
      }
    }

    this.nativeFullscreenActive = false;
    this.setFallbackFullscreen(true);
    this.graphRef()?.refitAfterLayoutChange();
  }

  private async exitFullscreen(): Promise<void> {
    const panelEl = this.viewPanelRef()?.nativeElement;
    if (
      panelEl &&
      this.document.fullscreenElement === panelEl &&
      typeof this.document.exitFullscreen === 'function'
    ) {
      try {
        await this.document.exitFullscreen();
      } catch {
        // Ignore and reset local fullscreen state below.
      }
    }

    this.nativeFullscreenActive = false;
    this.setFallbackFullscreen(false);
    this.graphRef()?.refitAfterLayoutChange();
  }

  private setFallbackFullscreen(active: boolean): void {
    if (active) {
      if (this.previousBodyOverflow === null) {
        this.previousBodyOverflow = this.document.body.style.overflow;
        this.document.body.style.overflow = 'hidden';
      }
      this.isFullscreen.set(true);
    } else {
      this.restoreBodyOverflow();
      this.isFullscreen.set(false);
    }
  }

  private restoreBodyOverflow(): void {
    if (this.previousBodyOverflow !== null) {
      this.document.body.style.overflow = this.previousBodyOverflow;
      this.previousBodyOverflow = null;
    }
  }

  private navigate(
    queryParams: Record<string, string | number | boolean | null>,
    replaceUrl = false,
  ): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl });
  }
}
