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
import { QualityGateEditorComponent } from '../../../../components/quality-gate-editor/quality-gate-editor.component';
import {
  DEFAULT_QUALITY_GATE_POLICY,
  describeQualityGatePolicy,
  QualityGatePolicy,
  sameQualityGatePolicy,
  validateQualityGatePolicy,
} from '../../../../models/quality-gate.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ProjectDetail, UpdateProjectRequest } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { ToastService } from '../../../../services/toast.service';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/**
 * Per-project quality gate configuration: either inherit the server's global policy or define a
 * project-specific override. Admins only.
 */
@Component({
  selector: 'app-project-quality-gate',
  imports: [QualityGateEditorComponent],
  templateUrl: './project-quality-gate.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectQualityGateComponent {
  private readonly toasts = inject(ToastService);
  private readonly projects = inject(ProjectsService);

  readonly project = input.required<ProjectDetail>();
  /** Saved; the parent reloads the project. */
  readonly saved = output();

  protected readonly overriding = signal(false);
  protected readonly edited = signal<QualityGatePolicy>(DEFAULT_QUALITY_GATE_POLICY);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly globalPolicy = computed(
    () => this.project().defaultQualityGate ?? DEFAULT_QUALITY_GATE_POLICY,
  );
  protected readonly globalDescriptions = computed(() =>
    describeQualityGatePolicy(this.globalPolicy()),
  );
  protected readonly valid = computed(
    () => !this.overriding() || validateQualityGatePolicy(this.edited()) === null,
  );
  protected readonly dirty = computed(() => {
    const savedOverride = this.project().qualityGate ?? null;
    if (!this.overriding()) {
      return savedOverride !== null;
    }
    if (savedOverride === null) {
      return true;
    }
    return !sameQualityGatePolicy(this.edited(), savedOverride);
  });

  constructor() {
    trackUnsavedChanges(this.dirty);
    effect(() => {
      const current = this.project();
      const override = current.qualityGate ?? null;
      this.overriding.set(override !== null);
      this.edited.set(override ?? current.defaultQualityGate ?? DEFAULT_QUALITY_GATE_POLICY);
    });
  }

  protected setMode(override: boolean): void {
    if (this.overriding() === override) {
      return;
    }
    this.overriding.set(override);
    if (override && this.project().qualityGate == null) {
      this.edited.set(this.globalPolicy());
    }
    this.error.set(null);
  }

  protected onPolicyChange(policy: QualityGatePolicy): void {
    this.edited.set(policy);
    this.error.set(null);
  }

  protected discard(): void {
    const current = this.project();
    const override = current.qualityGate ?? null;
    this.overriding.set(override !== null);
    this.edited.set(override ?? current.defaultQualityGate ?? DEFAULT_QUALITY_GATE_POLICY);
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    if (!this.valid()) {
      return;
    }

    const request: UpdateProjectRequest = this.overriding()
      ? { qualityGate: this.edited() }
      : { clearQualityGate: true };

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.projects.update(this.project().id, request);
      this.toasts.show(
        this.overriding()
          ? 'Project quality gate saved. Applies from the next scan.'
          : 'Quality gate reset to global default. Applies from the next scan.',
      );
      this.saved.emit();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the quality gate.'));
    } finally {
      this.busy.set(false);
    }
  }
}
