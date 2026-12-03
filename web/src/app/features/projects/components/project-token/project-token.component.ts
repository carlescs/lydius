import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { ProjectToken } from '../../models/project.model';

/** Shows a project's new CI token once, with how to use it. The server keeps only its hash. */
@Component({
  selector: 'app-project-token',
  templateUrl: './project-token.component.html',
  styleUrl: './project-token.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectTokenComponent {
  readonly token = input.required<ProjectToken>();
  readonly dismissed = output();

  protected readonly copied = signal(false);

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.token().token);
      this.copied.set(true);
    } catch {
      // No clipboard access (e.g. plain HTTP): the token stays selectable in the field.
    }
  }
}
