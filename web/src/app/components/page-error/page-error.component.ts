import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { LoadErrorComponent } from '../load-error/load-error.component';

/**
 * Stands in for a page whose subject could not be loaded. When the API says it does not exist (404),
 * trying again is pointless: it says so and links to where to go instead. For anything else it shows
 * the projected text and offers to try again (`retry`).
 */
@Component({
  selector: 'app-page-error',
  imports: [RouterLink, LoadErrorComponent],
  templateUrl: './page-error.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class PageErrorComponent {
  /** The resource's error. */
  readonly error = input.required<unknown>();
  /** What to say when it does not exist: a heading, why that may be, and a link onwards. */
  readonly missingTitle = input.required<string>();
  readonly missingText = input.required<string>();
  readonly backLink = input.required<string | readonly string[]>();
  readonly backQueryParams = input<Params>();
  readonly backLabel = input.required<string>();
  readonly retry = output();

  protected readonly missing = computed(() => {
    const error = this.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
}
