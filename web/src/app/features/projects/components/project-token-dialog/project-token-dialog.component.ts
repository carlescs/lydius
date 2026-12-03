import { Dialog, DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ProjectToken } from '../../models/project.model';

/** Shows a project's new CI token once, with how to use it. The server keeps only its hash. */
@Component({
  selector: 'app-project-token-dialog',
  templateUrl: './project-token-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class ProjectTokenDialogComponent {
  protected readonly ref = inject(DialogRef);
  protected readonly token = inject<ProjectToken>(DIALOG_DATA);
  protected readonly copied = signal(false);

  /** Opens the dialog; resolves once the user is done with it. */
  static show(dialog: Dialog, token: ProjectToken): Promise<unknown> {
    const ref = dialog.open(ProjectTokenDialogComponent, {
      data: token,
      ariaLabelledBy: 'project-token-title',
      // The token is shown only once: closing takes a deliberate "Done".
      disableClose: true,
    });
    return firstValueFrom(ref.closed);
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.token.token);
      this.copied.set(true);
    } catch {
      // No clipboard access (e.g. plain HTTP): the token stays selectable in the field.
    }
  }
}
