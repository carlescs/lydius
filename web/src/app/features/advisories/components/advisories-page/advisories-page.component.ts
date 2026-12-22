import { ScrollingModule } from '@angular/cdk/scrolling';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { ActiveFilter } from '../../../../components/list-toolbar/list-toolbar.model';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import {
  ADVISORY_SORT_OPTIONS,
  AdvisoryListItem,
  AdvisorySort,
  defaultSortDir,
  ECOSYSTEMS,
  Ecosystem,
  SortDir,
} from '../../models/advisory.model';
import { AdvisoriesService, AdvisoryListParams } from '../../services/advisories.service';

const SORT_STORAGE_KEY = 'lydius.advisories.sort';

interface SavedSort {
  readonly sort: AdvisorySort;
  readonly dir: SortDir;
}

function toAdvisorySort(value: unknown): AdvisorySort | undefined {
  return ADVISORY_SORT_OPTIONS.find((o) => o.value === value)?.value;
}

function toSortDir(value: unknown): SortDir | undefined {
  return value === 'asc' || value === 'desc' ? value : undefined;
}

function readSavedSort(): SavedSort {
  try {
    const raw = localStorage.getItem(SORT_STORAGE_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as { sort?: unknown; dir?: unknown };
      const sort = toAdvisorySort(parsed.sort);
      if (sort) {
        return { sort, dir: toSortDir(parsed.dir) ?? defaultSortDir(sort) };
      }
    }
  } catch {
    // Ignore storage errors or invalid JSON.
  }
  return { sort: 'severity', dir: 'desc' };
}

function writeSavedSort(saved: SavedSort): void {
  try {
    localStorage.setItem(SORT_STORAGE_KEY, JSON.stringify(saved));
  } catch {
    // Ignore storage errors (e.g. private browsing quota).
  }
}

/**
 * `/advisories`: every OSV advisory (CVE/GHSA) the server synced, with text search, severity and
 * ecosystem filters, and server-side sorting. The list is virtualized and loads further pages while
 * scrolling. Filter state lives in the query string
 * (`?q=…&severity=High&ecosystem=npm&sort=published&dir=asc`, ADR 0006, ADR 0058), while the chosen
 * sort column and direction are remembered in `localStorage`.
 */
@Component({
  selector: 'app-advisories-page',
  imports: [
    DatePipe,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
    ListToolbarComponent,
    SeverityBadgeComponent,
    ScrollingModule,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
  ],
  templateUrl: './advisories-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdvisoriesPageComponent {
  private readonly service = inject(AdvisoriesService);
  private readonly router = inject(Router);

  /** Query parameters. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  readonly severity = input(undefined, {
    transform: (v: unknown): Severity | undefined => SEVERITIES.find((s) => s === v),
  });
  readonly ecosystem = input(undefined, {
    transform: (v: unknown): Ecosystem | undefined => ECOSYSTEMS.find((e) => e === v),
  });
  readonly sort = input<AdvisorySort | undefined, unknown>(undefined, {
    transform: toAdvisorySort,
  });
  readonly dir = input<SortDir | undefined, unknown>(undefined, {
    transform: toSortDir,
  });

  protected readonly severities = SEVERITIES;
  protected readonly ecosystems = ECOSYSTEMS;
  protected readonly sortOptions = ADVISORY_SORT_OPTIONS;

  private readonly savedSort = signal<SavedSort>(readSavedSort());

  protected readonly effectiveSort = computed<AdvisorySort>(
    () => this.sort() ?? this.savedSort().sort,
  );
  protected readonly effectiveDir = computed<SortDir>(
    () =>
      this.dir() ??
      (this.sort() !== undefined ? defaultSortDir(this.sort()!) : this.savedSort().dir),
  );

  private readonly params = computed<AdvisoryListParams>(() => ({
    q: this.q().trim() || undefined,
    severity: this.severity(),
    ecosystem: this.ecosystem(),
    sort: this.effectiveSort(),
    dir: this.effectiveDir(),
  }));

  protected readonly advisories = createInfiniteList(
    (page) => this.service.page(() => ({ ...this.params(), page: page() })),
    { resetKey: computed(() => JSON.stringify(this.params())) },
  );

  /**
   * Height of every row in px: the virtual scroll places rows by it, so the template gives each row
   * exactly this height and cuts off longer text.
   */
  protected readonly rowHeight = 80;
  protected readonly trackById = (_: number, item: AdvisoryListItem) => item.id;

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q().trim() ? [{ key: 'q', label: `“${this.q().trim()}”` }] : []),
    ...(this.severity() ? [{ key: 'severity', label: this.severity()! }] : []),
    ...(this.ecosystem() ? [{ key: 'ecosystem', label: this.ecosystem()! }] : []),
  ]);

  protected readonly summary = computed(() => {
    if (!this.advisories.latest()) return '';
    const total = this.advisories.total();
    const noun = total === 1 ? 'advisory' : 'advisories';
    return this.activeFilters().length > 0 ? `${total} ${noun} matching` : `${total} ${noun}`;
  });

  protected setParam(name: string, value: string): void {
    void this.router.navigate([], {
      queryParams: { [name]: value === '' ? null : value },
      queryParamsHandling: 'merge',
    });
  }

  /** Switches sort column (using its default direction) or toggles direction when already active. */
  protected sortBy(column: AdvisorySort): void {
    const dir: SortDir =
      this.effectiveSort() === column
        ? this.effectiveDir() === 'asc'
          ? 'desc'
          : 'asc'
        : defaultSortDir(column);
    this.applySort(column, dir);
  }

  /** Sets the sort column (from the mobile dropdown), resetting direction to that column's default. */
  protected setSort(value: string): void {
    const sort = toAdvisorySort(value) ?? 'severity';
    this.applySort(sort, defaultSortDir(sort));
  }

  /** Sets the sort direction (from the mobile direction button). */
  protected setDir(dir: SortDir): void {
    this.applySort(this.effectiveSort(), dir);
  }

  private applySort(sort: AdvisorySort, dir: SortDir): void {
    const next: SavedSort = { sort, dir };
    this.savedSort.set(next);
    writeSavedSort(next);
    void this.router.navigate([], {
      queryParams: { sort, dir },
      queryParamsHandling: 'merge',
    });
  }

  protected ariaSort(column: AdvisorySort): 'ascending' | 'descending' | null {
    if (this.effectiveSort() !== column) return null;
    return this.effectiveDir() === 'asc' ? 'ascending' : 'descending';
  }

  protected sortArrow(column: AdvisorySort): string {
    if (this.effectiveSort() !== column) return '';
    return this.effectiveDir() === 'asc' ? ' ↑' : ' ↓';
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, severity: null, ecosystem: null },
      queryParamsHandling: 'merge',
    });
  }

  /** The packages a list item affects, as a compact label. */
  protected packageLabel(item: AdvisoryListItem): string {
    return [...new Set(item.packages.map((p) => `${p.ecosystem}:${p.name}`))].join(', ');
  }
}
