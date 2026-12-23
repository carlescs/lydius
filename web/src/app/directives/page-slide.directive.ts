import { Directive, ElementRef, inject, input, OnChanges, SimpleChanges } from '@angular/core';

const SLIDE: KeyframeAnimationOptions = {
  duration: 400,
  easing: 'cubic-bezier(0.4, 0, 0.2, 1)',
};

/**
 * Goes around a paged list, its only child, and turns its pages like a carousel when `appPageSlide`,
 * the number of the page shown, changes: a later page pushes the old one out to the left, an earlier
 * one to the right. The first page shown, and new contents of the same page (a live update), do not
 * move; nor does anything for users who prefer reduced motion.
 */
@Directive({ selector: '[appPageSlide]', host: { class: 'relative block' } })
export class PageSlideDirective implements OnChanges {
  readonly page = input.required<number>({ alias: 'appPageSlide' });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private stop?: () => void;

  /** Runs before the list inside gets its new rows, so the old page can still be copied. */
  ngOnChanges({ page }: SimpleChanges<PageSlideDirective>): void {
    if (!page || page.firstChange) return;
    this.stop?.();
    const list = this.host.firstElementChild as HTMLElement | null;
    // No animations outside a browser.
    if (!list?.animate) return;
    if (globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return;
    this.slide(list, page.currentValue > page.previousValue ? 1 : -1);
  }

  private slide(list: HTMLElement, direction: 1 | -1): void {
    // The old page is only a picture on its way out: nothing to read, focus or click.
    const old = list.cloneNode(true) as HTMLElement;
    old.inert = true;
    old.setAttribute('aria-hidden', 'true');
    old.style.cssText = 'position: absolute; inset: 0 0 auto';
    this.host.append(old);
    // Only while sliding, so focus rings are not cut off the rest of the time.
    this.host.style.overflow = 'clip';

    // A page's width and a gap, so the two never touch.
    const [right, left] = ['calc(100% + 2rem)', 'calc(-100% - 2rem)'];
    const [from, to] = direction > 0 ? [right, left] : [left, right];
    const entering = list.animate([{ translate: from, offset: 0 }], SLIDE);
    old.animate([{ translate: to, offset: 1 }], { ...SLIDE, fill: 'forwards' });
    const stop = () => {
      entering.onfinish = null;
      entering.cancel();
      old.remove();
      this.host.style.overflow = '';
      this.stop = undefined;
    };
    entering.onfinish = stop;
    this.stop = stop;
  }
}
