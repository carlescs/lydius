import { ScrollingModule } from '@angular/cdk/scrolling';
import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { COLLAPSE_FROM_GROUPS, GROUP_ROWS_STEP } from '../../models/finding-groups';
import {
  FindingFilter,
  FindingGroupBy,
  FindingGroupSummary,
  FindingItem,
  FindingScope,
  FindingSort,
} from '../../models/finding.model';
import { FindingGroupRowsComponent } from '../finding-group-rows/finding-group-rows.component';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';

/**
 * Findings of one analysis, as given (already filtered, sorted and paged by the server). Each message
 * links to the finding's page, which shows the affected code, or for fixed findings to the fix. Dismissed findings are marked and muted.
 *
 * With `groups` (the server grouped the list, ADR 0058) it shows one level of group headers instead, each with
 * the count, the worst severity and the new findings over the whole filtered list; a group's findings load when
 * it is opened. Groups start collapsed from six groups on. Filters narrow the list, grouping only arranges it.
 */
@Component({
  selector: 'app-findings-table',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    ScrollingModule,
    SeverityBadgeComponent,
    DismissalReasonPipe,
    FindingKindPipe,
    FindingGroupRowsComponent,
    InfiniteScrollFooterComponent,
    InfiniteVirtualScrollDirective,
  ],
  templateUrl: './findings-table.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsTableComponent {
  /** The listed analysis; a finding of another analysis (`FindingItem.analysisId`) links to its own. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  readonly findings = input<readonly FindingItem[]>([]);
  /**
   * For the baseline's findings an analysis fixed: that analysis. Each message then links to the
   * fix (the code before and after) instead of the finding's page.
   */
  readonly fixedIn = input<string | null>(null);
  /** The groups of a grouped list, over the whole filtered list; null for a flat one. */
  readonly groups = input<readonly FindingGroupSummary[] | null>(null);
  /** How the list is grouped. */
  readonly groupBy = input<FindingGroupBy>('none');
  /** The list's filter and scope, to ask for the findings of a group. */
  readonly filter = input<FindingFilter | null>(null);
  readonly scope = input<FindingScope>('analysis');
  /** Set to make the Severity, Finding and Location headers sort buttons. */
  readonly sortable = input(false);
  readonly sort = input<FindingSort | ''>('');
  readonly sortChange = output<FindingSort | undefined>();
  /** Infinite scrolling inputs/outputs for flat lists. */
  readonly total = input(0);
  readonly pageSize = input(50);
  readonly hasMore = input(false);
  readonly loadingMore = input(false);
  readonly loadMoreError = input<unknown>(undefined);
  readonly loadMore = output<void>();
  readonly retryLoadMore = output<void>();

  private readonly mode = signal<'all' | 'none' | null>(null);
  private readonly overrides = signal<Readonly<Record<string, boolean>>>({});
  private readonly groupLimits = signal<Readonly<Record<string, number>>>({});

  protected readonly trackByFinding = (_: number, f: FindingItem) => f.id;
  protected readonly trackByGroup = (_: number, g: FindingGroupSummary) => g.key;

  protected limitFor(key: string): number {
    return this.groupLimits()[key] ?? GROUP_ROWS_STEP;
  }

  protected setLimit(key: string, limit: number): void {
    this.groupLimits.update((m) => ({ ...m, [key]: limit }));
  }

  protected isOpen(key: string): boolean {
    const own = this.overrides()[key];
    if (own !== undefined) return own;
    const mode = this.mode();
    return mode ? mode === 'all' : (this.groups()?.length ?? 0) < COLLAPSE_FROM_GROUPS;
  }

  protected toggle(key: string): void {
    this.overrides.update((o) => ({ ...o, [key]: !this.isOpen(key) }));
  }

  protected setAll(open: boolean): void {
    this.mode.set(open ? 'all' : 'none');
    this.overrides.set({});
  }

  protected ariaSort(column: 'severity' | 'rule' | 'location'): 'ascending' | 'none' {
    const sort = this.sort();
    const active = column === 'severity' ? sort === '' : sort === column;
    return active ? 'ascending' : 'none';
  }

  /**
   * The list's filter, passed on to each finding's page so it links back to this list and to the previous
   * and next finding in it.
   */
  readonly listParams = input<Params | null>(null);

  protected itemParams(index: number): Params | null {
    const params = this.listParams();
    if (!params) return null;
    const page = Math.floor(index / Math.max(1, this.pageSize())) + 1;
    return { ...params, page: page > 1 ? page : null };
  }
}
