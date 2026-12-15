import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { ActiveFilter } from '../../../../components/list-toolbar/list-toolbar.model';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ServerSettingsService } from '../../../settings/services/server-settings.service';
import {
  defaultState,
  effectiveState,
  groupRules,
  RULE_STATES,
  RuleDefinition,
  RuleParameterDefinition,
  RuleState,
  RuleStates,
  sameOverrides,
  sameStates,
  SeverityOverrides,
  withOverride,
  withState,
} from '../../models/rule.model';
import { RulesService } from '../../services/rules.service';
import { SeveritySelectComponent } from '../severity-select/severity-select.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';

/**
 * `/settings/rules`: the rule plugins the server loaded (with the ones it left out, and a reload), and every
 * rule they bring, by plugin, with the parameters projects may set (ADR 0040). Admins turn rules on or off and
 * change their severity for every project here, and roll both back to the rule's own (ADR 0048, 0069).
 * `?q=…&status=Disabled&severity=High&changed=true` searches the rules (name, id, description, group), shows those
 * with one state or of one severity, or only those with a severity changed (ADR 0058).
 */
@Component({
  selector: 'app-rules-page',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    ListToolbarComponent,
    SeverityBadgeComponent,
    SeveritySelectComponent,
  ],
  templateUrl: './rules-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RulesPageComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(RulesService);
  private readonly serverSettings = inject(ServerSettingsService);
  private readonly router = inject(Router);

  /** Query parameters. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  readonly severity = input(undefined, {
    transform: (v: unknown): Severity | undefined => SEVERITIES.find((s) => s === v),
  });
  readonly changed = input(false, { transform: booleanAttribute });
  readonly status = input(undefined, {
    transform: (v: unknown): RuleState | undefined => RULE_STATES.find((s) => s === v),
  });

  protected readonly severities = SEVERITIES;
  protected readonly ruleStates = RULE_STATES;
  protected readonly defaultState = defaultState;
  protected readonly rules = this.service.rules();
  protected readonly plugins = this.service.plugins();

  /** The rules that match the search and filters; a severity means the one a rule has now. */
  protected readonly visibleRules = computed(() => {
    const search = this.q().trim().toLowerCase();
    const severity = this.severity();
    const changed = this.changed();
    const status = this.status();
    return this.rules.value().filter((rule) => {
      const current = this.overrides()[rule.id] ?? rule.severity;
      return (
        (!status || this.stateOf(rule) === status) &&
        (!severity || current === severity) &&
        (!changed || rule.id in this.overrides()) &&
        (!search ||
          `${rule.name} ${rule.id} ${rule.description} ${rule.group ?? ''}`
            .toLowerCase()
            .includes(search))
      );
    });
  });
  protected readonly groups = computed(() => groupRules(this.visibleRules()));

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q().trim() ? [{ key: 'q', label: `“${this.q().trim()}”` }] : []),
    ...(this.status() ? [{ key: 'status', label: this.status()! }] : []),
    ...(this.severity() ? [{ key: 'severity', label: this.severity()! }] : []),
    ...(this.changed() ? [{ key: 'changed', label: 'Severity changed' }] : []),
  ]);
  protected readonly summary = computed(() => {
    const total = this.rules.value().length;
    const shown = this.visibleRules().length;
    const noun = total === 1 ? 'rule' : 'rules';
    return this.activeFilters().length > 0 ? `${shown} of ${total} ${noun}` : `${total} ${noun}`;
  });

  /** The server-wide settings, for the rule states and severity overrides. */
  protected readonly settings = this.serverSettings.settings();
  /** Severity overrides as edited (not saved yet). */
  protected readonly overrides = signal<SeverityOverrides>({});
  protected readonly savedOverrides = computed(
    () => this.settings.value()?.severityOverrides ?? {},
  );
  /** Rule states as edited (not saved yet); a rule left out follows its plugin's default. */
  protected readonly states = signal<RuleStates>({});
  protected readonly savedStates = computed(() => this.settings.value()?.ruleStates ?? {});
  protected readonly dirty = computed(
    () =>
      !sameOverrides(this.overrides(), this.savedOverrides()) ||
      !sameStates(this.states(), this.savedStates()),
  );
  /** How many of the listed rules are turned on or off against their default. */
  protected readonly stateCount = computed(
    () => this.rules.value().filter((rule) => rule.id in this.states()).length,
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
    effect(() => this.states.set(this.savedStates()));
  }

  protected setParam(name: 'q' | 'status' | 'severity' | 'changed', value: string | boolean): void {
    void this.router.navigate([], {
      queryParams: { [name]: value || null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, status: null, severity: null, changed: null },
      queryParamsHandling: 'merge',
    });
  }

  protected stateOf(rule: RuleDefinition): RuleState {
    return effectiveState(rule, this.states());
  }

  protected setState(rule: RuleDefinition, state: RuleState): void {
    // Choosing the rule's own default is the same as no choice.
    this.states.set(withState(this.states(), rule.id, state === defaultState(rule) ? null : state));
  }

  protected overrideOf(rule: RuleDefinition): Severity | null {
    return this.overrides()[rule.id] ?? null;
  }

  protected setOverride(rule: RuleDefinition, severity: Severity | null): void {
    // Choosing the rule's own severity is the same as no override.
    const value = severity === rule.severity ? null : severity;
    this.overrides.set(withOverride(this.overrides(), rule.id, value));
  }

  /** Every listed rule back to its own state and severity (saved with the button next to it). */
  protected resetAll(): void {
    const listed = new Set(this.rules.value().map((rule) => rule.id));
    const unlisted = <T>(map: Readonly<Record<string, T>>) =>
      Object.fromEntries(Object.entries(map).filter(([id]) => !listed.has(id)));
    this.overrides.set(unlisted(this.overrides()));
    this.states.set(unlisted(this.states()));
  }

  protected discard(): void {
    this.overrides.set(this.savedOverrides());
    this.states.set(this.savedStates());
    this.saveError.set(null);
  }

  protected async save(): Promise<void> {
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
