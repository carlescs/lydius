import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { Severity } from '../../../../models/analysis.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ServerSettingsService } from '../../../settings/services/server-settings.service';
import {
  groupRules,
  RuleDefinition,
  RuleParameterDefinition,
  sameOverrides,
  SeverityOverrides,
  withOverride,
} from '../../models/rule.model';
import { RulesService } from '../../services/rules.service';
import { SeveritySelectComponent } from '../severity-select/severity-select.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';

/**
 * `/settings/rules`: the rule plugins the server loaded (with the ones it left out, and a reload), and every
 * rule they bring, by plugin, with the parameters projects may set (ADR 0040). Admins change the severity
 * of rules for every project here, and roll it back to the rule's own (ADR 0048).
 */
@Component({
  selector: 'app-rules-page',
  imports: [SkeletonComponent, LoadErrorComponent, SeverityBadgeComponent, SeveritySelectComponent],
  templateUrl: './rules-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RulesPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(RulesService);
  private readonly serverSettings = inject(ServerSettingsService);

  protected readonly rules = this.service.rules();
  protected readonly plugins = this.service.plugins();
  protected readonly groups = computed(() => groupRules(this.rules.value()));

  /** The server-wide settings, for the severity overrides. */
  protected readonly settings = this.serverSettings.settings();
  /** Severity overrides as edited (not saved yet). */
  protected readonly overrides = signal<SeverityOverrides>({});
  protected readonly savedOverrides = computed(
    () => this.settings.value()?.severityOverrides ?? {},
  );
  protected readonly overridesDirty = computed(
    () => !sameOverrides(this.overrides(), this.savedOverrides()),
  );
  /** How many of the listed rules have a severity of their own choosing. */
  protected readonly overrideCount = computed(
    () => this.rules.value().filter((rule) => rule.id in this.overrides()).length,
  );
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);

  protected readonly reloading = signal(false);
  protected readonly reloadError = signal<string | null>(null);

  constructor() {
    // Follow the settings as loaded (again after each save).
    effect(() => this.overrides.set(this.savedOverrides()));
  }

  protected overrideOf(rule: RuleDefinition): Severity | null {
    return this.overrides()[rule.id] ?? null;
  }

  protected setOverride(rule: RuleDefinition, severity: Severity | null): void {
    // Choosing the rule's own severity is the same as no override.
    const value = severity === rule.severity ? null : severity;
    this.overrides.set(withOverride(this.overrides(), rule.id, value));
  }

  /** Every listed rule back to its own severity (saved with the button next to it). */
  protected resetOverrides(): void {
    const listed = new Set(this.rules.value().map((rule) => rule.id));
    this.overrides.set(
      Object.fromEntries(Object.entries(this.overrides()).filter(([id]) => !listed.has(id))),
    );
  }

  protected discardOverrides(): void {
    this.overrides.set(this.savedOverrides());
    this.saveError.set(null);
  }

  protected async saveOverrides(): Promise<void> {
    this.saving.set(true);
    this.saveError.set(null);
    try {
      const saved = await this.serverSettings.update({ severityOverrides: this.overrides() });
      this.settings.set(saved);
      this.toasts.show("Severities saved. They apply from each project's next scan.");
    } catch (error) {
      this.saveError.set(apiErrorMessage(error, 'The severities could not be saved.'));
    } finally {
      this.saving.set(false);
    }
  }

  /** Reads the server's plugins folder again, then the rules. */
  protected async reload(): Promise<void> {
    this.reloading.set(true);
    this.reloadError.set(null);
    try {
      const list = await this.service.reloadPlugins();
      this.plugins.set(list);
      this.rules.reload();
    } catch (error) {
      this.reloadError.set(apiErrorMessage(error, 'The plugins could not be reloaded.'));
    } finally {
      this.reloading.set(false);
    }
  }

  /** "Maximum complexity: 15 (1 to 1000)". */
  protected describe(parameter: RuleParameterDefinition): string {
    const range =
      parameter.minimum !== null && parameter.maximum !== null
        ? ` (${parameter.minimum} to ${parameter.maximum})`
        : parameter.options
          ? ` (${parameter.options.join(', ')})`
          : '';
    const fallback = parameter.default === null ? '' : `: ${String(parameter.default)}`;
    return `${parameter.label}${fallback}${range}`;
  }
}
