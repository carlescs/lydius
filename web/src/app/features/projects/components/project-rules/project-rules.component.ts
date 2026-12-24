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
import { Severity } from '../../../../models/analysis.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { RuleParameterFieldComponent } from '../../../rules/components/rule-parameter-field/rule-parameter-field.component';
import { SeveritySelectComponent } from '../../../rules/components/severity-select/severity-select.component';
import {
  RuleFilterChange,
  RuleToolbarComponent,
} from '../../../rules/components/rule-toolbar/rule-toolbar.component';
import { RuleDisclosure } from '../../../rules/models/rule-disclosure';
import { filterRules, RuleFilter } from '../../../rules/models/rule-filter';
import {
  changedKeys,
  changedRulesText,
  effectiveState,
  groupRules,
  parameterError,
  parameterValue,
  RuleDefinition,
  RuleGroup,
  RuleParameterDefinition,
  RuleParameterValue,
  RULE_STATES,
  RuleSettings,
  RuleState,
  RuleStates,
  sameOverrides,
  sameSettings,
  sameStates,
  settingsToSave,
  SeverityOverrides,
  withOverride,
  withState,
} from '../../../rules/models/rule.model';
import { RulesService } from '../../../rules/services/rules.service';
import { ProjectDetail } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SaveBarComponent } from '../../../../components/save-bar/save-bar.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';
import { trackUnsavedChanges } from '../../../../services/unsaved-changes.service';

/**
 * Which rules run on a project and how they are set up: a state per rule (inherited from the server-wide
 * settings, or the project's own: on or off; ADR 0069), grouped by plugin, and a
 * form control for each parameter a rule declares, built from its definition (ADR 0040), and the severity
 * its findings get: inherited from the server-wide settings, or the project's own (ADR 0048). Saved together.
 * The rules are listed like the server's in Settings (ADR 0085). Admins only.
 */
@Component({
  selector: 'app-project-rules',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    IconComponent,
    SaveBarComponent,
    RuleToolbarComponent,
    SeveritySelectComponent,
    RuleParameterFieldComponent,
  ],
  templateUrl: './project-rules.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectRulesComponent {
  private readonly toasts = inject(ToastService);
  private readonly projects = inject(ProjectsService);

  readonly project = input.required<ProjectDetail>();
  /** The selection was saved; the page reloads the project. */
  readonly saved = output();

  protected readonly rules = inject(RulesService).rules();
  /** The filters, from the page's query string. */
  readonly filter = input<RuleFilter>({});
  readonly filterChange = output<RuleFilterChange>();

  protected readonly visibleRules = computed(() =>
    filterRules(this.rules.hasValue() ? this.rules.value() : [], this.filter(), {
      state: (rule) => (this.isEnabled(rule) ? 'Enabled' : 'Disabled'),
      severity: (rule) => this.overrideOf(rule) ?? this.inherited(rule),
      changed: (rule) => this.isChanged(rule),
    }),
  );
  protected readonly filtered = computed(() => Object.values(this.filter()).some(Boolean));
  protected readonly groups = computed(() => groupRules(this.visibleRules()));
  protected readonly disclosure = new RuleDisclosure(
    this.groups,
    computed(() => JSON.stringify(this.filter())),
  );
  /** The buttons that change a whole group say when they leave out rules the filters hide. */
  protected readonly bulk = computed(() => (this.filtered() ? 'All shown' : 'All'));

  protected readonly ruleStates = RULE_STATES;
  /** The project's rule states as edited (not saved yet); rules left out inherit. */
  protected readonly states = signal<RuleStates>({});
  /** Parameter values as edited (not saved yet); a null value is an empty number field. */
  protected readonly settings = signal<
    Readonly<Record<string, Readonly<Record<string, RuleParameterValue | null>>>>
  >({});
  /** The project's severity overrides as edited (not saved yet); rules left out inherit. */
  protected readonly overrides = signal<SeverityOverrides>({});
  /** How many of the listed rules have a severity the project chose. */
  protected readonly overrideCount = computed(
    () => this.rules.value().filter((rule) => rule.id in this.overrides()).length,
  );
  /** How many of the listed rules the project sets up for itself. */
  protected readonly changedCount = computed(
    () => this.rules.value().filter((rule) => this.isChanged(rule)).length,
  );
  /** Names the rule whose setting has no valid value: it may be in a closed group. */
  protected readonly problem = computed(() => {
    const invalid = this.rules
      .value()
      .find((rule) =>
        rule.parameters.some(
          (parameter) => parameterError(parameter, this.valueOf(rule, parameter)) !== null,
        ),
      );
    return invalid ? `Check the settings of ${invalid.name}.` : null;
  });
  protected readonly dirty = computed(
    () =>
      !sameStates(this.states(), this.project().ruleStates) ||
      !sameSettings(this.toSave(), this.project().ruleSettings) ||
      !sameOverrides(this.overrides(), this.project().severityOverrides ?? {}),
  );
  protected readonly unsavedText = computed(() => {
    if (!this.dirty()) return '';
    const saved = this.project();
    const sameValues = (a: RuleSettings[string] = {}, b: RuleSettings[string] = {}) =>
      sameSettings({ rule: a }, { rule: b });
    return changedRulesText(
      new Set([
        ...changedKeys(this.states(), saved.ruleStates),
        ...changedKeys(this.overrides(), saved.severityOverrides ?? {}),
        ...changedKeys(this.toSave(), saved.ruleSettings, sameValues),
      ]),
    );
  });
  protected readonly enabledCount = computed(
    () => this.rules.value().filter((rule) => this.isEnabled(rule)).length,
  );

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    trackUnsavedChanges(this.dirty);
    // Follow the project as loaded (again after each save).
    effect(() => {
      this.states.set(this.project().ruleStates);
      this.settings.set(this.project().ruleSettings);
      this.overrides.set(this.project().severityOverrides ?? {});
    });
  }

  /** The state a rule gets without a project choice: the server-wide one, else its own. */
  protected inheritedState(rule: RuleDefinition): RuleState {
    return effectiveState(rule, this.project().defaultRuleStates);
  }

  /** The project's own state for a rule, or null when it inherits. */
  protected stateOf(rule: RuleDefinition): RuleState | null {
    return this.states()[rule.id] ?? null;
  }

  /** `''` inherits again. */
  protected setState(rule: RuleDefinition, state: RuleState | ''): void {
    this.states.set(withState(this.states(), rule.id, state || null));
  }

  /** Whether the project chose the rule's state, severity or settings, as edited. */
  protected isChanged(rule: RuleDefinition): boolean {
    return (
      rule.id in this.states() ||
      rule.id in this.overrides() ||
      rule.parameters.some((p) => this.valueOf(rule, p) !== p.default)
    );
  }

  /** The severity a rule gets without a project override: the server-wide one, else its own. */
  protected inherited(rule: RuleDefinition): Severity | null {
    return this.project().defaultSeverityOverrides?.[rule.id] ?? rule.severity;
  }

  protected overrideOf(rule: RuleDefinition): Severity | null {
    return this.overrides()[rule.id] ?? null;
  }

  protected setOverride(rule: RuleDefinition, severity: Severity | null): void {
    this.overrides.set(withOverride(this.overrides(), rule.id, severity));
  }

  /** Every listed rule inherits its severity again (saved with the rest). */
  protected resetOverrides(): void {
    const listed = new Set(this.rules.value().map((rule) => rule.id));
    this.overrides.set(
      Object.fromEntries(Object.entries(this.overrides()).filter(([id]) => !listed.has(id))),
    );
  }

  /** The value a parameter's field shows: as edited, else the project's, else the default. */
  protected valueOf(
    rule: RuleDefinition,
    parameter: RuleParameterDefinition,
  ): RuleParameterValue | null {
    const edited = this.settings()[rule.id];
    return edited && parameter.name in edited
      ? edited[parameter.name]
      : parameterValue(this.project().ruleSettings, rule, parameter);
  }

  protected setParameter(
    rule: RuleDefinition,
    parameter: RuleParameterDefinition,
    value: RuleParameterValue | null,
  ): void {
    const current = this.settings();
    this.settings.set({ ...current, [rule.id]: { ...current[rule.id], [parameter.name]: value } });
  }

  protected isEnabled(rule: RuleDefinition): boolean {
    return effectiveState(rule, this.project().defaultRuleStates, this.states()) === 'Enabled';
  }

  protected enabledIn(group: Pick<RuleGroup, 'rules'>): number {
    return group.rules.filter((rule) => this.isEnabled(rule)).length;
  }

  /** Whether every rule of a plugin, or of one of its groups, already has `state` (null: inherits). */
  protected allIn(group: Pick<RuleGroup, 'rules'>, state: RuleState | null): boolean {
    return group.rules.every((rule) => this.stateOf(rule) === state);
  }

  /** Turns every rule of a plugin, or of one of its groups, on or off, or lets them all inherit. */
  protected setGroup(group: Pick<RuleGroup, 'rules'>, state: RuleState | null): void {
    let next = this.states();
    for (const rule of group.rules) {
      next = withState(next, rule.id, state);
    }
    this.states.set(next);
  }

  protected reset(): void {
    this.states.set(this.project().ruleStates);
    this.settings.set(this.project().ruleSettings);
    this.overrides.set(this.project().severityOverrides ?? {});
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.projects.update(this.project().id, {
        ruleStates: this.states(),
        ruleSettings: this.toSave(),
        severityOverrides: this.overrides(),
      });
      this.toasts.show('Rules saved. They apply from the next scan.');
      this.saved.emit();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'The rules could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }

  /** Values that differ from the defaults, plus settings of rules no loaded plugin lists. */
  private toSave(): RuleSettings {
    const edited: Record<string, Record<string, RuleParameterValue>> = {};
    for (const rule of this.rules.value()) {
      for (const parameter of rule.parameters) {
        const value = this.valueOf(rule, parameter);
        if (value !== null) {
          (edited[rule.id] ??= {})[parameter.name] = value;
        }
      }
    }
    return settingsToSave(this.rules.value(), this.project().ruleSettings, edited);
  }
}
