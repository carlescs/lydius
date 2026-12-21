import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  OnDestroy,
  output,
  signal,
} from '@angular/core';
import { SearchShortcutDirective } from '../../directives/search-shortcut.directive';
import { IconComponent } from '../icon/icon.component';
import { ActiveFilter, ToolbarOption } from './list-toolbar.model';

/**
 * The toolbar every list shares: text search, filters (projected into the `filters` slot), an optional sort
 * and group-by control, a result summary and removable chips for the filters that are set. Pages keep all
 * state in the query string and pass it in; the toolbar only emits changes (ADR 0006, ADR 0058).
 *
 * On a phone the filters collapse behind one "Filters" button with a count badge; search stays visible.
 * `/` anywhere on the page (outside a field) puts the cursor in the search box.
 */
@Component({
  selector: 'app-list-toolbar',
  imports: [SearchShortcutDirective, IconComponent],
  templateUrl: './list-toolbar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListToolbarComponent implements OnDestroy {
  /** Accessible name and placeholder of the search box, e.g. "Search findings". Omit for no search. */
  readonly searchLabel = input<string | null>(null);
  readonly search = input('');
  readonly sortOptions = input<readonly ToolbarOption[]>([]);
  /** Set when the table's headers sort the list: the sort control then shows only below `md`, where they are hidden. */
  readonly sortInHeaders = input(false);
  readonly sort = input('');
  readonly sortDir = input<'asc' | 'desc' | undefined>(undefined);
  readonly groupOptions = input<readonly ToolbarOption[]>([]);
  readonly groupBy = input('');
  readonly activeFilters = input<readonly ActiveFilter[]>([]);
  /** Result summary, announced to screen readers when it changes, e.g. "12 of 48 findings". */
  readonly summary = input('');
  /** Whether the filters slot has content; hides the phone "Filters" button otherwise. */
  readonly hasFilterControls = input(true);

  readonly searchChange = output<string>();
  readonly sortChange = output<string>();
  readonly sortDirChange = output<'asc' | 'desc'>();
  readonly groupByChange = output<string>();
  readonly removeFilter = output<string>();
  readonly clearAll = output<void>();

  protected readonly filtersOpen = signal(false);
  protected readonly badge = computed(
    () => this.activeFilters().filter((f) => f.key !== 'q').length,
  );
  protected readonly hasAnyFilter = computed(() => this.activeFilters().length > 0);

  private timer: ReturnType<typeof setTimeout> | undefined;

  ngOnDestroy(): void {
    clearTimeout(this.timer);
  }

  /** Waits for a pause in typing before telling the page, so each keystroke is not a request. */
  protected onSearch(value: string): void {
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.searchChange.emit(value.trim()), 300);
  }

  protected submitSearch(value: string): void {
    clearTimeout(this.timer);
    this.searchChange.emit(value.trim());
  }
}
