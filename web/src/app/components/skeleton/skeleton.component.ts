import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** What is loading, so the placeholder has about its shape and the page jumps less when it lands. */
export type SkeletonShape = 'lines' | 'table' | 'page';

/**
 * A placeholder while data loads, in place of a "Loading…" line: grey bars in the shape of what comes
 * (`lines` of text, a `table`, or a detail `page` with its header and tiles). It pulses unless the user
 * asks for reduced motion, and says "Loading…" to screen readers.
 */
@Component({
  selector: 'app-skeleton',
  templateUrl: './skeleton.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class SkeletonComponent {
  readonly shape = input<SkeletonShape>('lines');
  /** Lines of text, or table rows. */
  readonly rows = input(3);

  protected readonly rowList = computed(() => Array.from({ length: this.rows() }, (_, i) => i));
}
