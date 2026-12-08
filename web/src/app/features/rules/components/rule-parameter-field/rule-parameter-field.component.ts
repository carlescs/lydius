import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import {
  parameterError,
  RuleParameterDefinition,
  RuleParameterValue,
} from '../../models/rule.model';

/**
 * One rule parameter's form control, built from the definition the plugin declares (ADR 0040): a number
 * field with its range, a checkbox, a text field or a list of choices. Shows why a value is invalid and
 * offers to go back to the default.
 */
@Component({
  selector: 'app-rule-parameter-field',
  templateUrl: './rule-parameter-field.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RuleParameterFieldComponent {
  readonly ruleId = input.required<string>();
  readonly parameter = input.required<RuleParameterDefinition>();
  /** The value in effect: the project's, else the default. */
  readonly value = input<RuleParameterValue | null>(null);
  readonly disabled = input(false);
  /** A new value; null while a number field is empty. */
  readonly valueChange = output<RuleParameterValue | null>();

  protected readonly key = computed(() => `${this.ruleId()}:${this.parameter().name}`);
  protected readonly inputId = computed(
    () => `param-${this.key().replace(/[^A-Za-z0-9_-]/g, '-')}`,
  );
  protected readonly error = computed(() => parameterError(this.parameter(), this.value()));
  protected readonly isDefault = computed(() => this.value() === this.parameter().default);
  protected readonly step = computed(() => (this.parameter().type === 'Integer' ? 1 : 'any'));

  protected onNumber(target: EventTarget | null): void {
    const value = (target as HTMLInputElement).valueAsNumber;
    this.valueChange.emit(Number.isNaN(value) ? null : value);
  }

  protected onText(target: EventTarget | null): void {
    this.valueChange.emit((target as HTMLInputElement | HTMLSelectElement).value);
  }

  protected onCheck(target: EventTarget | null): void {
    this.valueChange.emit((target as HTMLInputElement).checked);
  }

  protected resetToDefault(): void {
    this.valueChange.emit(this.parameter().default);
  }
}
