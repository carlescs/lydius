import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';

/** What a project's pages show when the project could not be loaded, or does not exist (any more). */
@Component({
  selector: 'app-project-load-error',
  imports: [PageErrorComponent],
  templateUrl: './project-load-error.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class ProjectLoadErrorComponent {
  /** The project resource's error. */
  readonly error = input.required<unknown>();
  readonly retry = output();
}
