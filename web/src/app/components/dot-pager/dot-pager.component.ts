import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

/** Dots shown at most; with more pages, the window slides and its outer dots shrink. */
const MAX_DOTS = 7;

/**
 * A dot page indicator for a carousel-like panel: one dot per page (the current one a pill),
 * with previous/next buttons and the arrow keys. `page` counts from 0. Hidden with one page.
 */
@Component({
  selector: 'app-dot-pager',
  imports: [IconComponent],
  templateUrl: './dot-pager.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class DotPagerComponent {
  readonly page = model.required<number>();
  readonly count = input.required<number>();
  /** What is paged, e.g. "Open issues by project": names the group of dots. */
  readonly label = input.required<string>();

  protected readonly dots = computed(() => {
    const count = this.count();
    const page = this.page();
    const size = Math.min(count, MAX_DOTS);
    const start = Math.min(Math.max(page - Math.floor(MAX_DOTS / 2), 0), count - size);
    return Array.from({ length: size }, (_, i) => {
      const index = start + i;
      const edge = (i === 0 && start > 0) || (i === size - 1 && start + size < count);
      return { index, current: index === page, small: edge && index !== page };
    });
  });

  protected go(page: number): void {
    this.page.set(Math.min(Math.max(page, 0), this.count() - 1));
  }

  protected onKey(event: KeyboardEvent): void {
    const target = {
      ArrowLeft: this.page() - 1,
      ArrowRight: this.page() + 1,
      Home: 0,
      End: this.count() - 1,
    }[event.key];
    if (target === undefined) return;
    event.preventDefault();
    this.go(target);
  }
}
