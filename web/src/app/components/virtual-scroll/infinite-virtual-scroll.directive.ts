import { CdkVirtualScrollViewport } from '@angular/cdk/scrolling';
import { Directive, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

/**
 * Triggers `loadMore` when an attached `CdkVirtualScrollViewport` renders near the end of its
 * currently loaded items.
 */
@Directive({
  selector: 'cdk-virtual-scroll-viewport[appInfiniteVirtualScroll]',
})
export class InfiniteVirtualScrollDirective {
  private readonly viewport = inject(CdkVirtualScrollViewport);

  readonly hasMore = input(false);
  readonly loading = input(false);
  readonly thresholdItems = input(10);
  readonly loadMore = output<void>();

  constructor() {
    this.viewport.renderedRangeStream.pipe(takeUntilDestroyed()).subscribe((range) => {
      if (!this.hasMore() || this.loading()) return;
      const total = this.viewport.getDataLength();
      if (total === 0) return;
      if (range.end >= total - this.thresholdItems()) {
        this.loadMore.emit();
      }
    });
  }
}
