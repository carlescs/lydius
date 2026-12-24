import { Dialog } from '@angular/cdk/dialog';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import {
  AUTO_OPEN_NEW_GROUPS,
  COLLAPSE_FROM_GROUPS,
  GROUP_ROWS_STEP,
} from '../../models/finding-groups';
import {
  FindingFilter,
  FindingGroupBy,
  FindingGroupSummary,
  FindingItem,
  FindingScope,
  FindingSort,
  IssueDismissal,
} from '../../models/finding.model';
import { findingRows, trackFindingRow } from '../../models/finding-rows';
import { FindingSelection, MAX_DISMISSED_AT_ONCE } from '../../models/finding-selection';
import { LiveUpdatesService } from '../../../../services/live-updates.service';
import { ToastService } from '../../../../services/toast.service';
import { ListPlaceService } from '../../services/list-place.service';
import {
  DismissDialogComponent,
  DismissDialogData,
} from '../dismiss-dialog/dismiss-dialog.component';
import { FindingGroupRowsComponent } from '../finding-group-rows/finding-group-rows.component';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';

/**
 * Findings of one analysis, as given (already filtered, sorted and paged by the server). Each message
 * links to the finding's page, which shows the affected code, or for fixed findings to the fix. Dismissed findings are marked and muted.
 *
 * With `groups` (the server grouped the list, ADR 0058) it shows one level of group headers instead, each with
 * the count, the worst severity and the new findings over the whole filtered list; a group's findings load when
 * it is opened. Groups start collapsed from six groups on, except the first ones with new findings. Filters
 * narrow the list, grouping only arranges it.
 *
 * Findings with the same rule, severity and message (the server marks them with `repeat` and keeps them together)
 * show as one issue: a row with the message and the number of locations, which opens to list the locations
 * (ADR 0072). Repeats start folded.
 *
 * Coming back from a finding, the list is as it was left; findings can be ticked to dismiss them together (ADR 0083).
 */
@Component({
  selector: 'app-findings-table',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    ScrollingModule,
    IconComponent,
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
export class FindingsTableComponent implements OnInit {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly dialog = inject(Dialog);
  private readonly live = inject(LiveUpdatesService);
  private readonly places = inject(ListPlaceService);
  private readonly toasts = inject(ToastService);
  private stopRestoring?: () => void;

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

  private readonly openRepeats = signal<ReadonlySet<string>>(new Set());

  /** Whether a repeated issue is open; given to each group, which lists its own rows. */
  protected readonly isRepeatOpen = (openKey: string): boolean => this.openRepeats().has(openKey);

  /** The rows of a flat list. */
  protected readonly rows = computed(() => findingRows(this.findings(), this.isRepeatOpen));
  protected readonly trackByRow = trackFindingRow;
  protected readonly trackByGroup = (_: number, g: FindingGroupSummary) => g.key;

  protected limitFor(key: string): number {
    return this.groupLimits()[key] ?? GROUP_ROWS_STEP;
  }

  protected setLimit(key: string, limit: number): void {
    this.groupLimits.update((m) => ({ ...m, [key]: limit }));
  }

  /** Groups that start open although the list is long: the first ones with new findings, and the worst one
   * when that is critical or high. */
  private readonly openedFirst = computed(() => {
    const groups = this.groups() ?? [];
    const open = groups.filter((g) => g.newCount > 0).slice(0, AUTO_OPEN_NEW_GROUPS);
    const worst =
      groups.find((g) => g.worst === 'Critical') ?? groups.find((g) => g.worst === 'High');
    return new Set([...open, ...(worst ? [worst] : [])].map((g) => g.key));
  });

  protected isOpen(key: string): boolean {
    const own = this.overrides()[key];
    if (own !== undefined) return own;
    const mode = this.mode();
    if (mode) return mode === 'all';
    return (this.groups()?.length ?? 0) < COLLAPSE_FROM_GROUPS || this.openedFirst().has(key);
  }

  protected toggleRepeat(openKey: string): void {
    this.openRepeats.update((open) => {
      const next = new Set(open);
      if (!next.delete(openKey)) next.add(openKey);
      return next;
    });
  }

  protected location(f: FindingItem): string {
    return f.line ? `${f.filePath}:${f.line}` : f.filePath;
  }

  protected toggle(key: string): void {
    this.overrides.update((o) => ({ ...o, [key]: !this.isOpen(key) }));
  }

  protected setAll(open: boolean): void {
    this.mode.set(open ? 'all' : 'none');
    this.overrides.set({});
  }

  /** The order of a sortable column: severity runs from most to least severe, the others from A to Z. */
  protected ariaSort(
    column: 'severity' | 'rule' | 'location',
  ): 'ascending' | 'descending' | 'none' {
    const sort = this.sort();
    if (column === 'severity') return sort === '' ? 'descending' : 'none';
    return sort === column ? 'ascending' : 'none';
  }

  /**
   * The list's filter, passed on to each finding's page so it links back to this list and to the previous
   * and next finding in it.
   */
  readonly listParams = input<Params | null>(null);

  /** Set to offer checkboxes on the findings that are not dismissed, to dismiss several together. */
  readonly selectable = input(false);
  /** Findings of the list were dismissed: the page loads the list again. */
  readonly dismissed = output<void>();

  protected readonly selection = new FindingSelection();
  protected readonly maxSelected = MAX_DISMISSED_AT_ONCE;
  protected readonly columns = computed(() => (this.selectable() ? 4 : 3));

  /** The list, whatever is loaded of it: a changed filter is another list. */
  private readonly listKey = computed(() => {
    const { page: _, ...filter } = this.filter() ?? { page: 1 };
    return JSON.stringify([this.fixedIn(), this.analysisId(), this.scope(), filter]);
  });

  constructor() {
    effect(() => {
      this.listKey();
      this.selection.clear();
    });
    inject(DestroyRef).onDestroy(() => this.stopRestoring?.());
  }

  ngOnInit(): void {
    const place = this.places.placeIn(this.listKey());
    if (!place) return;
    this.mode.set(place.mode);
    this.overrides.set(place.groups);
    this.groupLimits.set(place.groupLimits);
    this.openRepeats.set(new Set(place.repeats));
    this.stopRestoring = this.places.restoreScroll(place, () => this.linkOf(place.findingId));
  }

  private linkOf(findingId: number): HTMLElement | null {
    // On phones and wide screens the link is in another column; only one of them shows.
    const links = this.element.querySelectorAll<HTMLElement>(`a[data-finding="${findingId}"]`);
    return [...links].find((link) => link.getClientRects().length > 0) ?? null;
  }

  /** A finding is being opened: this is where the user returns to. */
  protected leaveFor(finding: FindingItem, event: Event): void {
    this.places.remember(this.listKey(), {
      mode: this.mode(),
      groups: this.overrides(),
      groupLimits: this.groupLimits(),
      repeats: [...this.openRepeats()],
      findingId: finding.id,
      top: (event.currentTarget as HTMLElement).getBoundingClientRect().top,
      scrollY: window.scrollY,
    });
  }

  protected async dismissSelected(): Promise<void> {
    const ref = this.dialog.open<IssueDismissal, DismissDialogData>(DismissDialogComponent, {
      data: { analysisId: this.analysisId(), findingIds: this.selection.all() },
      ariaLabelledBy: 'dismiss-dialog-title',
    });
    const count = this.selection.count();
    if (!(await firstValueFrom(ref.closed))) return;
    this.selection.clear();
    this.toasts.show(count === 1 ? 'Finding dismissed.' : `${count} findings dismissed.`);
    this.dismissed.emit();
    // The open groups and the counts around the list, also without a live connection.
    this.live.refresh();
  }
}
