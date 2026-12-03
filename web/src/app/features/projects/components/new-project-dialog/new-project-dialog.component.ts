import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { apiErrorMessage } from '../../../../services/api.service';
import { ProjectToken } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';

/** Adds a project (admins only). Closes with its CI token, which the caller shows once. */
@Component({
  selector: 'app-new-project-dialog',
  imports: [ReactiveFormsModule],
  templateUrl: './new-project-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class NewProjectDialogComponent {
  /** Opens the dialog; resolves with the new project's token, or `undefined` if cancelled. */
  static show(dialog: Dialog): Promise<ProjectToken | undefined> {
    const ref = dialog.open<ProjectToken>(NewProjectDialogComponent, {
      ariaLabelledBy: 'new-project-title',
    });
    return firstValueFrom(ref.closed);
  }

  private readonly projects = inject(ProjectsService);

  protected readonly ref = inject<DialogRef<ProjectToken>>(DialogRef);

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    repoUrl: [''],
    mainBranch: ['main', [Validators.required, Validators.maxLength(255)]],
  });

  protected async create(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { name, repoUrl, mainBranch } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);
    try {
      const token = await this.projects.create({
        name: name.trim(),
        repoUrl: repoUrl.trim() || null,
        mainBranch: mainBranch.trim() || null,
      });
      this.ref.close(token);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not create the project.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
