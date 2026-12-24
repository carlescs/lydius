import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { BranchRetentionEditorComponent } from '../../../../components/branch-retention-editor/branch-retention-editor.component';
import {
  BranchRetentionRule,
  sameBranchRetentionRules,
  validateBranchRetentionRules,
} from '../../../../models/branch-retention.model';
import { apiErrorMessage } from '../../../../services/api.service';
import {
  DEFAULT_BRANCH_WINDOW_DAYS,
  MAX_BRANCH_WINDOW_DAYS,
  MIN_BRANCH_WINDOW_DAYS,
} from '../../../projects/models/project.model';
import { ServerSettingsService } from '../../services/server-settings.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

export const DEFAULT_ANALYSIS_RETENTION_DAYS = 90;
export const MIN_ANALYSIS_RETENTION_DAYS = 0;
export const MAX_ANALYSIS_RETENTION_DAYS = 3650;

/** `/settings/server`: server-wide switches and defaults. */
@Component({
  selector: 'app-server-settings-page',
  imports: [
    PageHeaderComponent,
    SkeletonComponent,
    LoadErrorComponent,
    RouterLink,
    BranchRetentionEditorComponent,
  ],
  templateUrl: './server-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerSettingsPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(ServerSettingsService);

  protected readonly minWindowDays = MIN_BRANCH_WINDOW_DAYS;
  protected readonly maxWindowDays = MAX_BRANCH_WINDOW_DAYS;
  protected readonly minRetentionDays = MIN_ANALYSIS_RETENTION_DAYS;
  protected readonly maxRetentionDays = MAX_ANALYSIS_RETENTION_DAYS;

  protected readonly settings = this.service.settings();
  /** `value()` throws while the settings could not be loaded. */
  private readonly saved = computed(() =>
    this.settings.hasValue() ? this.settings.value() : undefined,
  );
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly windowDaysInput = signal(String(DEFAULT_BRANCH_WINDOW_DAYS));
  protected readonly windowSaving = signal(false);
  protected readonly windowError = signal<string | null>(null);
  protected readonly windowDaysUnchanged = computed(() => {
    const current = this.saved();
    return !!current && this.windowDaysInput().trim() === String(current.activeBranchWindowDays);
  });

  protected readonly retentionDaysInput = signal(String(DEFAULT_ANALYSIS_RETENTION_DAYS));
  protected readonly retentionSaving = signal(false);
  protected readonly retentionError = signal<string | null>(null);
  protected readonly retentionDaysUnchanged = computed(() => {
    const current = this.saved();
    return !!current && this.retentionDaysInput().trim() === String(current.analysisRetentionDays);
  });

  protected readonly branchRules = signal<readonly BranchRetentionRule[]>([]);
  protected readonly branchRulesSaving = signal(false);
  protected readonly branchRulesError = signal<string | null>(null);
  protected readonly branchRulesUnchanged = computed(() => {
    const current = this.saved();
    return (
      !!current && sameBranchRetentionRules(this.branchRules(), current.branchRetentionRules ?? [])
    );
  });
  protected readonly branchRulesValid = computed(
    () => validateBranchRetentionRules(this.branchRules()) === null,
  );

  constructor() {
    trackUnsavedChanges(
      () =>
        !!this.saved() &&
        !(
          this.windowDaysUnchanged() &&
          this.retentionDaysUnchanged() &&
          this.branchRulesUnchanged()
        ),
    );
    effect(() => {
      const current = this.saved();
      if (current) {
        this.windowDaysInput.set(String(current.activeBranchWindowDays));
        this.retentionDaysInput.set(String(current.analysisRetentionDays));
        this.branchRules.set(current.branchRetentionRules ?? []);
      }
    });
  }

  protected discardBranchRules(): void {
    this.branchRules.set(this.saved()?.branchRetentionRules ?? []);
    this.branchRulesError.set(null);
  }

  protected async saveBranchRules(): Promise<void> {
    if (!this.branchRulesValid()) {
      return;
    }
    this.branchRulesSaving.set(true);
    this.branchRulesError.set(null);
    try {
      const saved = await this.service.update({
        branchRetentionRules: this.branchRules().map((rule) => ({
          pattern: rule.pattern.trim(),
          days: rule.days,
        })),
      });
      this.settings.set(saved);
      this.toasts.show(
        saved.branchRetentionRules.some((rule) => rule.days > 0)
          ? 'Saved. Inactive branches are removed at the next cleanup.'
          : 'Saved. No branch is removed automatically.',
      );
    } catch (error) {
      this.branchRulesError.set(apiErrorMessage(error, 'Could not save the rules.'));
    } finally {
      this.branchRulesSaving.set(false);
    }
  }

  protected async setMcp(input: HTMLInputElement): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    try {
      const saved = await this.service.update({ mcpEnabled: input.checked });
      this.settings.set(saved);
      this.toasts.show(
        saved.mcpEnabled
          ? 'MCP is on. Users can make access tokens on their account page.'
          : 'MCP is off. Existing access tokens stop working until it is turned on again.',
      );
    } catch (error) {
      input.checked = !input.checked;
      this.error.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async saveBranchWindow(event: Event): Promise<void> {
    event.preventDefault();
    const raw = this.windowDaysInput().trim();
    const parsed = Number(raw);
    if (
      raw.length === 0 ||
      !Number.isInteger(parsed) ||
      parsed < MIN_BRANCH_WINDOW_DAYS ||
      parsed > MAX_BRANCH_WINDOW_DAYS
    ) {
      this.windowError.set(
        `Enter a whole number between ${MIN_BRANCH_WINDOW_DAYS} and ${MAX_BRANCH_WINDOW_DAYS} (0 shows all).`,
      );
      return;
    }

    this.windowSaving.set(true);
    this.windowError.set(null);
    try {
      const saved = await this.service.update({ activeBranchWindowDays: parsed });
      this.settings.set(saved);
      this.toasts.show(
        saved.activeBranchWindowDays === 0
          ? 'Saved. Projects show all branches and merge requests by default.'
          : `Saved. Projects show branches and merge requests analyzed in the last ${saved.activeBranchWindowDays} day(s) by default.`,
      );
    } catch (error) {
      this.windowError.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.windowSaving.set(false);
    }
  }

  protected async saveAnalysisRetention(event: Event): Promise<void> {
    event.preventDefault();
    const raw = this.retentionDaysInput().trim();
    const parsed = Number(raw);
    if (
      raw.length === 0 ||
      !Number.isInteger(parsed) ||
      parsed < MIN_ANALYSIS_RETENTION_DAYS ||
      parsed > MAX_ANALYSIS_RETENTION_DAYS
    ) {
      this.retentionError.set(
        `Enter a whole number between ${MIN_ANALYSIS_RETENTION_DAYS} and ${MAX_ANALYSIS_RETENTION_DAYS} (0 keeps all).`,
      );
      return;
    }

    this.retentionSaving.set(true);
    this.retentionError.set(null);
    try {
      const saved = await this.service.update({ analysisRetentionDays: parsed });
      this.settings.set(saved);
      this.toasts.show(
        saved.analysisRetentionDays === 0
          ? 'Saved. All historical analyses are kept indefinitely.'
          : `Saved. Historical analyses older than ${saved.analysisRetentionDays} day(s) are cleaned up automatically.`,
      );
    } catch (error) {
      this.retentionError.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.retentionSaving.set(false);
    }
  }
}
