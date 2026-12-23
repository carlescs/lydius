import { Directive, effect, ElementRef, inject, input } from '@angular/core';

/**
 * Slides a paged list in when `appPageSlide`, the number of the page it shows, changes: from the
 * right for a later page, from the left for an earlier one. The first page shown, and new contents
 * of the same page (a live update), do not move; nor does anything for users who prefer reduced motion.
 */
@Directive({ selector: '[appPageSlide]' })
export class PageSlideDirective {
  readonly page = input.required<number>({ alias: 'appPageSlide' });

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    let shown: number | undefined;
    let running: Animation | undefined;
    effect(() => {
      const page = this.page();
      const from = shown;
      shown = page;
      if (from === undefined || from === page) return;
      if (globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return;
      running?.cancel();
      running = element.animate?.(
        [{ opacity: 0, translate: page > from ? '1rem' : '-1rem', offset: 0 }],
        { duration: 200, easing: 'ease-out' },
      );
    });
  }
}
