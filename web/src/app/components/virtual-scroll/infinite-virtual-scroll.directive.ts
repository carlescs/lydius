import { CdkVirtualScrollViewport } from '@angular/cdk/scrolling';
import {
  afterNextRender,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

/**
 * Triggers `loadMore` when an attached `CdkVirtualScrollViewport` renders near the end of its
 * currently loaded items, and keeps window-scrolled viewports sized to their rendered content
 * so variable/expanded rows never clip or overlap following content.
 */
@Directive({
  selector:
    'cdk-virtual-scroll-viewport[appInfiniteVirtualScroll], cdk-virtual-scroll-viewport[scrollWindow]',
})
export class InfiniteVirtualScrollDirective {
  private readonly viewport = inject(CdkVirtualScrollViewport);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);

  readonly hasMore = input(false);
  readonly loading = input(false);
  readonly thresholdItems = input(10);
  readonly loadMore = output<void>();

  constructor() {
    this.viewport.renderedRangeStream.pipe(takeUntilDestroyed()).subscribe((range) => {
      this.syncMinHeight();
      if (!this.hasMore() || this.loading()) return;
      const total = this.viewport.getDataLength();
      if (total === 0) return;
      if (range.end >= total - this.thresholdItems()) {
        this.loadMore.emit();
      }
    });

    // The viewport renders its wrapper after this constructor has run.
    afterNextRender(() => {
      if (typeof ResizeObserver === 'undefined') return;
      const wrapper = this.elementRef.nativeElement.querySelector(
        '.cdk-virtual-scroll-content-wrapper',
      );
      if (!wrapper) return;
      const observer = new ResizeObserver(() => this.syncMinHeight());
      observer.observe(wrapper);
      this.destroyRef.onDestroy(() => observer.disconnect());
    });
  }

  private syncMinHeight(): void {
    const host = this.elementRef.nativeElement;
    const wrapper = host.querySelector('.cdk-virtual-scroll-content-wrapper') as HTMLElement | null;
    if (!wrapper) return;
    const offset = this.viewport.getOffsetToRenderedContentStart() ?? 0;
    const height = wrapper.offsetHeight;
    if (height > 0) {
      host.style.minHeight = `${offset + height}px`;
    }
  }
}
