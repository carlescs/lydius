import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/**
 * Footer for infinite-scrolling lists: shows loading state, retry on error, or an accessible
 * fallback button to load the next page.
 */
@Component({
  selector: 'app-infinite-scroll-footer',
  template: `
    @if (error()) {
      <div class="flex items-center justify-center gap-3 py-3 text-sm text-danger" role="alert">
        <span>Could not load more items.</span>
        <button type="button" class="btn" (click)="retry.emit()">Retry</button>
      </div>
    } @else if (loading()) {
      <p class="py-3 text-center text-sm text-fg-muted" role="status">Loading more…</p>
    } @else if (hasMore()) {
      <div class="flex justify-center py-3">
        <button type="button" class="btn" (click)="loadMore.emit()">
          Load more ({{ loaded() }} of {{ total() }})
        </button>
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InfiniteScrollFooterComponent {
  readonly loaded = input.required<number>();
  readonly total = input.required<number>();
  readonly hasMore = input.required<boolean>();
  readonly loading = input(false);
  readonly error = input<unknown>(undefined);
  readonly loadMore = output<void>();
  readonly retry = output<void>();
}
