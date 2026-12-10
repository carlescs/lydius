import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * The top of a detail page, laid out the same way everywhere: a breadcrumb (`[pageBreadcrumb]`), the
 * title (`[pageTitle]`, an `h1`) with a line under it (`[pageSubtitle]`), and the page's status or
 * actions on the right (`[pageActions]`), which move under the title on narrow screens.
 */
@Component({
  selector: 'app-page-header',
  templateUrl: './page-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class PageHeaderComponent {}
