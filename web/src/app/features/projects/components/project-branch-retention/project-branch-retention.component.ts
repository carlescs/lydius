import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { BranchRetentionEditorComponent } from '../../../../components/branch-retention-editor/branch-retention-editor.component';
import {
  BranchRetentionRule,
  describeBranchRetentionRule,
  sameBranchRetentionRules,
  validateBranchRetentionRules,
} from '../../../../models/branch-retention.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ToastService } from '../../../../services/toast.service';
import { ProjectDetail, UpdateProjectRequest } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/**
 * Per-project branch cleanup: inherit the server's branch removal rules or use the project's own
 * (ADR 0061). Admins only.
 */
@Component({
  selector: 'app-project-branch-retention',
  imports: [BranchRetentionEditorComponent],
  templateUrl: './project-branch-retention.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectBranchRetentionComponent {
  private readonly toasts = inject(ToastService);
  private readonly projects = inject(ProjectsService);

  readonly project = input.required<ProjectDetail>();
  /** Saved; the parent reloads the project. */
  readonly saved = output();

  protected readonly overriding = signal(false);
  protected readonly edited = signal<readonly BranchRetentionRule[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly globalRules = computed(() => this.project().defaultBranchRetentionRules ?? []);
  protected readonly globalDescriptions = computed(() =>
    this.globalRules().map(describeBranchRetentionRule),
  );
  protected readonly valid = computed(
    () => !this.overriding() || validateBranchRetentionRules(this.edited()) === null,
  );
  protected readonly dirty = computed(() => {
    const savedOverride = this.project().branchRetentionRules ?? null;
    if (!this.overriding()) {
      return savedOverride !== null;
    }
    return savedOverride === null || !sameBranchRetentionRules(this.edited(), savedOverride);
  });

  constructor() {
    trackUnsavedChanges(this.dirty);
    effect(() => this.reset(this.project()));
  }

  protected setMode(override: boolean): void {
    if (this.overriding() === override) {
      return;
    }
    this.overriding.set(override);
    if (override && this.project().branchRetentionRules == null) {
      this.edited.set(this.globalRules());
    }
    this.error.set(null);
  }

  protected onRulesChange(rules: readonly BranchRetentionRule[]): void {
    this.edited.set(rules);
    this.error.set(null);
  }

  protected discard(): void {
    this.reset(this.project());
  }

  protected async save(): Promise<void> {
    if (!this.valid()) {
      return;
    }
    const request: UpdateProjectRequest = this.overriding()
      ? {
          branchRetentionRules: this.edited().map((rule) => ({
            pattern: rule.pattern.trim(),
            days: rule.days,
          })),
        }
      : { clearBranchRetentionRules: true };

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.projects.update(this.project().id, request);
      this.toasts.show(
        this.overriding()
          ? 'Branch cleanup rules saved. They apply at the next cleanup.'
          : 'Branch cleanup reset to the server rules.',
      );
      this.saved.emit();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the branch cleanup rules.'));
    } finally {
      this.busy.set(false);
    }
  }

  private reset(project: ProjectDetail): void {
    const override = project.branchRetentionRules ?? null;
    this.overriding.set(override !== null);
    this.edited.set(override ?? project.defaultBranchRetentionRules ?? []);
    this.error.set(null);
  }
}
