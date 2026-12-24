import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { QualityGateEditorComponent } from '../../../../components/quality-gate-editor/quality-gate-editor.component';
import {
  DEFAULT_QUALITY_GATE_POLICY,
  QualityGatePolicy,
  sameQualityGatePolicy,
  validateQualityGatePolicy,
} from '../../../../models/quality-gate.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ServerSettingsService } from '../../services/server-settings.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/** `/settings/quality-gate`: global default quality gate conditions. Admins only. */
@Component({
  selector: 'app-quality-gate-settings-page',
  imports: [
    PageHeaderComponent,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
    QualityGateEditorComponent,
  ],
  templateUrl: './quality-gate-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QualityGateSettingsPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(ServerSettingsService);

  protected readonly settings = this.service.settings();
  protected readonly edited = signal<QualityGatePolicy>(DEFAULT_QUALITY_GATE_POLICY);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly valid = computed(() => validateQualityGatePolicy(this.edited()) === null);
  protected readonly dirty = computed(() => {
    // `value()` throws while the settings could not be loaded.
    const current = this.settings.hasValue() ? this.settings.value() : null;
    return !!current && !sameQualityGatePolicy(this.edited(), current.qualityGate);
  });
  protected readonly isDefault = computed(() =>
    sameQualityGatePolicy(this.edited(), DEFAULT_QUALITY_GATE_POLICY),
  );

  constructor() {
    trackUnsavedChanges(this.dirty);
    effect(() => {
      if (this.settings.hasValue()) {
        this.edited.set(this.settings.value().qualityGate);
      }
    });
  }

  protected onPolicyChange(policy: QualityGatePolicy): void {
    this.edited.set(policy);
    this.error.set(null);
  }

  protected discard(): void {
    const current = this.settings.value();
    if (current) {
      this.edited.set(current.qualityGate);
    }
    this.error.set(null);
  }

  protected restoreDefault(): void {
    this.edited.set(DEFAULT_QUALITY_GATE_POLICY);
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    if (!this.valid()) {
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    try {
      const saved = await this.service.update({ qualityGate: this.edited() });
      this.settings.set(saved);
      this.edited.set(saved.qualityGate);
      this.toasts.show(
        'Quality gate saved. Changes apply to new scans and when issues are dismissed or reopened.',
      );
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the quality gate.'));
    } finally {
      this.saving.set(false);
    }
  }
}
