import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';

/**
 * Picks the severity a rule's findings get (ADR 0048): one of the severities, or the first option, which
 * leaves the rule's severity to what it falls back to (the rule's own, or for a project the server-wide one)
 * and so rolls back an override.
 */
@Component({
  selector: 'app-severity-select',
  templateUrl: './severity-select.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeveritySelectComponent {
  readonly ruleId = input.required<string>();
  readonly ruleName = input.required<string>();
  /** The override, or null when there is none. */
  readonly value = input<Severity | null>(null);
  /** The severity the rule gets without an override. */
  readonly fallback = input.required<Severity>();
  /** What the first option says it does: "Default" (the rule's own) or "Inherit" (the server-wide one). */
  readonly fallbackLabel = input('Default');
  readonly disabled = input(false);
  /** A new override; null rolls back to the fallback. */
  readonly valueChange = output<Severity | null>();

  protected readonly severities = SEVERITIES;
  protected readonly inputId = computed(
    () => `severity-${this.ruleId().replace(/[^A-Za-z0-9_-]/g, '-')}`,
  );

  protected onChange(target: EventTarget | null): void {
    const value = (target as HTMLSelectElement).value;
    this.valueChange.emit(value === '' ? null : (value as Severity));
  }
}
