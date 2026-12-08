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
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { RuleParameterFieldComponent } from '../../../rules/components/rule-parameter-field/rule-parameter-field.component';
import {
  groupRules,
  parameterError,
  parameterValue,
  RuleDefinition,
  RuleGroup,
  RuleParameterDefinition,
  RuleParameterValue,
  RuleSettings,
  sameSettings,
  settingsToSave,
} from '../../../rules/models/rule.model';
import { RulesService } from '../../../rules/services/rules.service';
import { ProjectDetail } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';

/**
 * Which rules run on a project and how they are set up: one checkbox per rule, grouped by plugin, and a
 * form control for each parameter a rule declares, built from its definition (ADR 0040). Saved together.
 * Admins only.
 */
@Component({
  selector: 'app-project-rules',
  imports: [SeverityBadgeComponent, RuleParameterFieldComponent],
  templateUrl: './project-rules.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectRulesComponent {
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
      !sameSettings(this.toSave(), this.project().ruleSettings),
  );
  protected readonly enabledCount = computed(
    () => this.rules.value().filter((rule) => !this.disabled().has(rule.id)).length,
  );

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  constructor() {
    // Follow the project as loaded (again after each save).
    effect(() => {
      this.disabled.set(new Set(this.project().disabledRules));
      this.settings.set(this.project().ruleSettings);
    });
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
    this.notice.set(null);
  }

  protected isEnabled(id: string): boolean {
    return !this.disabled().has(id);
  }

  protected enabledIn(group: RuleGroup): number {
    return group.rules.filter((rule) => this.isEnabled(rule.id)).length;
  }

  protected toggle(id: string, enabled: boolean): void {
    this.setRules([id], enabled);
  }

  /** Turns every rule of the group on or off. */
  protected setGroup(group: RuleGroup, enabled: boolean): void {
    this.setRules(
      group.rules.map((rule) => rule.id),
      enabled,
    );
  }

  protected reset(): void {
    this.disabled.set(new Set(this.project().disabledRules));
    this.settings.set(this.project().ruleSettings);
    this.notice.set(null);
    this.error.set(null);
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      const disabledRules = [...this.disabled()].sort((a, b) => a.localeCompare(b));
      await this.projects.update(this.project().id, {
        disabledRules,
        ruleSettings: this.toSave(),
      });
      this.notice.set('Rules saved. They apply from the next scan.');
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
    this.notice.set(null);
  }
}

function sameIds(a: ReadonlySet<string>, b: ReadonlySet<string>): boolean {
  return a.size === b.size && [...a].every((id) => b.has(id));
}
