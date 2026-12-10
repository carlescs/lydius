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
  groupRules,
  parameterError,
  parameterValue,
  RuleDefinition,
  RuleGroup,
  RuleParameterDefinition,
  RuleParameterValue,
  RuleSettings,
  sameOverrides,
  sameSettings,
  settingsToSave,
  SeverityOverrides,
  withOverride,
} from '../../../rules/models/rule.model';
import { RulesService } from '../../../rules/services/rules.service';
import { ProjectDetail } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { ToastService } from '../../../../services/toast.service';

/**
 * Which rules run on a project and how they are set up: one checkbox per rule, grouped by plugin, and a
 * form control for each parameter a rule declares, built from its definition (ADR 0040), and the severity
 * its findings get: inherited from the server-wide settings, or the project's own (ADR 0048). Saved together.
 * Admins only.
 */
@Component({
  selector: 'app-project-rules',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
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
  protected readonly groups = computed(() => groupRules(this.rules.value()));

  /** Ids of the rules turned off, as edited (not saved yet). */
  protected readonly disabled = signal<ReadonlySet<string>>(new Set());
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
  /** Every parameter holds a valid value. */
  protected readonly settingsValid = computed(() =>
    this.rules
      .value()
      .every((rule) =>
        rule.parameters.every(
          (parameter) => parameterError(parameter, this.valueOf(rule, parameter)) === null,
        ),
      ),
  );
  protected readonly dirty = computed(
    () =>
      !sameIds(this.disabled(), new Set(this.project().disabledRules)) ||
      !sameSettings(this.toSave(), this.project().ruleSettings) ||
      !sameOverrides(this.overrides(), this.project().severityOverrides ?? {}),
  );
  protected readonly enabledCount = computed(
    () => this.rules.value().filter((rule) => !this.disabled().has(rule.id)).length,
  );

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    // Follow the project as loaded (again after each save).
    effect(() => {
      this.disabled.set(new Set(this.project().disabledRules));
      this.settings.set(this.project().ruleSettings);
      this.overrides.set(this.project().severityOverrides ?? {});
    });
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

  protected isEnabled(id: string): boolean {
    return !this.disabled().has(id);
  }

  protected enabledIn(group: Pick<RuleGroup, 'rules'>): number {
    return group.rules.filter((rule) => this.isEnabled(rule.id)).length;
  }

  protected toggle(id: string, enabled: boolean): void {
    this.setRules([id], enabled);
  }

  /** Turns every rule of a plugin, or of one of its groups, on or off. */
  protected setGroup(group: Pick<RuleGroup, 'rules'>, enabled: boolean): void {
    this.setRules(
      group.rules.map((rule) => rule.id),
      enabled,
    );
  }

  protected reset(): void {
    this.disabled.set(new Set(this.project().disabledRules));
    this.settings.set(this.project().ruleSettings);
    this.overrides.set(this.project().severityOverrides ?? {});
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const disabledRules = [...this.disabled()].sort((a, b) => a.localeCompare(b));
      await this.projects.update(this.project().id, {
        disabledRules,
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

  private setRules(ids: readonly string[], enabled: boolean): void {
    const next = new Set(this.disabled());
    for (const id of ids) {
      if (enabled) {
        next.delete(id);
      } else {
        next.add(id);
      }
    }
    this.disabled.set(next);
  }
}

function sameIds(a: ReadonlySet<string>, b: ReadonlySet<string>): boolean {
  return a.size === b.size && [...a].every((id) => b.has(id));
}
