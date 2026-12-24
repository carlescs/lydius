import { Dialog } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { apiErrorMessage } from '../../../../services/api.service';
import { DialogService } from '../../../../services/dialog.service';
import {
  DEFAULT_BRANCH_WINDOW_DAYS,
  MAX_BRANCH_WINDOW_DAYS,
  MIN_BRANCH_WINDOW_DAYS,
  ProjectDetail,
  UpdateProjectRequest,
} from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { ProjectBranchRetentionComponent } from '../project-branch-retention/project-branch-retention.component';
import { ProjectTokenDialogComponent } from '../project-token-dialog/project-token-dialog.component';
import { ToastService } from '../../../../services/toast.service';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/** A project's settings, CI token and deletion, shown on its settings page. Admins only. */
@Component({
  selector: 'app-project-settings',
  imports: [ReactiveFormsModule, ProjectBranchRetentionComponent],
  templateUrl: './project-settings.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectSettingsComponent {
  private readonly toasts = inject(ToastService);
  private readonly projects = inject(ProjectsService);
  private readonly dialogs = inject(DialogService);
  private readonly dialog = inject(Dialog);

  readonly project = input.required<ProjectDetail>();
  /** The settings were saved; the page reloads the project. */
  readonly saved = output();
  /** The project is gone; the page leaves. */
  readonly deleted = output();

  protected readonly minWindowDays = MIN_BRANCH_WINDOW_DAYS;
  protected readonly maxWindowDays = MAX_BRANCH_WINDOW_DAYS;
  protected readonly defaultWindowDays = DEFAULT_BRANCH_WINDOW_DAYS;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    repoUrl: [''],
    mainBranch: ['', [Validators.required, Validators.maxLength(255)]],
    activeBranchWindowDays: new FormControl<number | null>(null, [
      Validators.min(MIN_BRANCH_WINDOW_DAYS),
      Validators.max(MAX_BRANCH_WINDOW_DAYS),
      Validators.pattern(/^\d+$/),
    ]),
  });

  constructor() {
    trackUnsavedChanges(() => this.form.dirty);
    // Follow the project as loaded (again after each save).
    effect(() => {
      const { name, repoUrl, mainBranch, activeBranchWindowDays } = this.project();
      this.form.reset({
        name,
        repoUrl: repoUrl ?? '',
        mainBranch,
        activeBranchWindowDays: activeBranchWindowDays ?? null,
      });
    });
  }

  protected async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { name, repoUrl, mainBranch, activeBranchWindowDays } = this.form.getRawValue();
    const branchWindow =
      activeBranchWindowDays === null
        ? { clearActiveBranchWindowDays: true }
        : { activeBranchWindowDays };
    const update: UpdateProjectRequest = {
      name: name.trim(),
      repoUrl: repoUrl.trim(),
      mainBranch: mainBranch.trim(),
      ...(this.form.controls.activeBranchWindowDays.dirty ? branchWindow : {}),
    };
    await this.run(async () => {
      await this.projects.update(this.project().id, update);
      this.form.markAsPristine();
      this.toasts.show('Settings saved.');
      this.saved.emit();
    }, 'The settings could not be saved.');
  }

  protected async rotateToken(): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: 'Issue a new CI token?',
      message: `The current token of ${this.project().name} stops working, so CI needs the new one.`,
      confirmLabel: 'Issue new token',
    });
    if (!confirmed) {
      return;
    }
    const token = await this.run(
      () => this.projects.rotateToken(this.project().id),
      'Could not issue a new token.',
    );
    if (token) {
      await ProjectTokenDialogComponent.show(this.dialog, token);
    }
  }

  protected async delete(): Promise<void> {
    const { id, name } = this.project();
    const confirmed = await this.dialogs.confirm({
      title: `Delete ${name}?`,
      message: 'All its branches, analyses and issues are deleted too. This cannot be undone.',
      confirmLabel: 'Delete project',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    await this.run(async () => {
      await this.projects.delete(id);
      this.deleted.emit();
    }, 'Could not delete the project.');
  }

  /** Runs an API call, showing `failure` (or the API's reason) when it fails. */
  private async run<T>(action: () => Promise<T>, failure: string): Promise<T | undefined> {
    this.busy.set(true);
    this.error.set(null);
    try {
      return await action();
    } catch (error) {
      this.error.set(apiErrorMessage(error, failure));
      return undefined;
    } finally {
      this.busy.set(false);
    }
  }
}
