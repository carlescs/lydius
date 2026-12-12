import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

/**
 * Says that something could not be loaded (the projected text) and offers to try again; the page
 * reloads its resource on `retry`.
 */
@Component({
  selector: 'app-load-error',
  imports: [IconComponent],
  templateUrl: './load-error.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class LoadErrorComponent {
  readonly retry = output();
}
