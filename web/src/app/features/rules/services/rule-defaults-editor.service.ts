import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { Severity } from '../../../models/analysis.model';
import { apiErrorMessage } from '../../../services/api.service';
import { ToastService } from '../../../services/toast.service';
import { trackUnsavedChanges } from '../../../services/unsaved-changes.service';
import { ServerSettingsService } from '../../settings/services/server-settings.service';
import {
  changedKeys,
  defaultState,
  effectiveState,
  RuleDefinition,
  RuleState,
  RuleStates,
  sameOverrides,
  sameStates,
  SeverityOverrides,
  withOverride,
  withState,
} from '../models/rule.model';

/**
 * The server-wide rule states and severity overrides of Settings → Rules as an admin edits them, until they are saved
 * to `/api/admin/settings` (ADR 0048, 0069). Provided by the page, so every visit starts from the saved settings.
 */
@Injectable()
export class RuleDefaultsEditor {
  private readonly serverSettings = inject(ServerSettingsService);
  private readonly toasts = inject(ToastService);

  /** The server-wide settings as saved. */
  readonly settings = this.serverSettings.settings();
  /** Severity overrides as edited (not saved yet). */
  readonly overrides = signal<SeverityOverrides>({});
  /** Rule states as edited (not saved yet); a rule left out follows its plugin's default. */
  readonly states = signal<RuleStates>({});
  /** `value()` throws while the settings could not be loaded. */
  private readonly saved = computed(() =>
    this.settings.hasValue() ? this.settings.value() : undefined,
  );
  private readonly savedOverrides = computed(() => this.saved()?.severityOverrides ?? {});
  private readonly savedStates = computed(() => this.saved()?.ruleStates ?? {});
  readonly dirty = computed(
    () =>
      !sameOverrides(this.overrides(), this.savedOverrides()) ||
      !sameStates(this.states(), this.savedStates()),
  );
  /** Rules with a state or severity that is not saved. */
  readonly unsaved = computed<ReadonlySet<string>>(
    () =>
      new Set([
        ...changedKeys(this.overrides(), this.savedOverrides()),
        ...changedKeys(this.states(), this.savedStates()),
      ]),
  );
  readonly saving = signal(false);
  readonly saveError = signal<string | null>(null);

  constructor() {
    trackUnsavedChanges(this.dirty);
    // Follow the settings as loaded (again after each save).
    effect(() => this.overrides.set(this.savedOverrides()));
    effect(() => this.states.set(this.savedStates()));
  }

  stateOf(rule: RuleDefinition): RuleState {
    return effectiveState(rule, this.states());
  }

  setState(rule: RuleDefinition, state: RuleState): void {
    // Choosing the rule's own default is the same as no choice.
    this.states.set(withState(this.states(), rule.id, state === defaultState(rule) ? null : state));
  }

  overrideOf(rule: RuleDefinition): Severity | null {
    return this.overrides()[rule.id] ?? null;
  }

  /** Whether the server sets the rule up differently from its plugin's default, as edited. */
  isChanged(rule: RuleDefinition): boolean {
    return rule.id in this.states() || rule.id in this.overrides();
  }

  setOverride(rule: RuleDefinition, severity: Severity | null): void {
    // Choosing the rule's own severity is the same as no override.
    const value = severity === rule.severity ? null : severity;
    this.overrides.set(withOverride(this.overrides(), rule.id, value));
  }

  /** The given rules back to their own state and severity (saved with `save`). */
  reset(ruleIds: ReadonlySet<string>): void {
    const others = <T>(map: Readonly<Record<string, T>>) =>
      Object.fromEntries(Object.entries(map).filter(([id]) => !ruleIds.has(id)));
    this.overrides.set(others(this.overrides()));
    this.states.set(others(this.states()));
  }

  discard(): void {
    this.overrides.set(this.savedOverrides());
    this.states.set(this.savedStates());
    this.saveError.set(null);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.saveError.set(null);
    try {
      const saved = await this.serverSettings.update({
        ruleStates: this.states(),
        severityOverrides: this.overrides(),
      });
      this.settings.set(saved);
      this.toasts.show("Rules saved. They apply from each project's next scan.");
    } catch (error) {
      this.saveError.set(apiErrorMessage(error, 'The rules could not be saved.'));
    } finally {
      this.saving.set(false);
    }
  }
}
