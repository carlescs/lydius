import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { apiErrorMessage } from '../../../../services/api.service';
import { ProjectToken } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';

/** Adds a project (admins only); emits its CI token, which is shown once. */
@Component({
  selector: 'app-new-project-form',
  imports: [ReactiveFormsModule],
  templateUrl: './new-project-form.component.html',
  styleUrl: './new-project-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewProjectFormComponent {
  private readonly projects = inject(ProjectsService);

  readonly created = output<ProjectToken>();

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
      this.form.reset();
      this.created.emit(token);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not create the project.'));
    } finally {
      this.submitting.set(false);
    }
  }
}
