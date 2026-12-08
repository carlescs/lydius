import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Severity } from '../../models/analysis.model';
import {
  MAX_QUALITY_GATE_CONDITIONS,
  MAX_QUALITY_GATE_ISSUES,
  nextAvailableQualityGateCondition,
  QUALITY_GATE_MATCHES,
  QUALITY_GATE_SCOPES,
  QUALITY_GATE_SEVERITIES,
  QualityGateCondition,
  QualityGatePolicy,
  QualityGateScope,
  QualityGateSeverityMatch,
  validateQualityGatePolicy,
} from '../../models/quality-gate.model';
import { IconComponent } from '../icon/icon.component';

/**
 * Edits the list of conditions in a {@link QualityGatePolicy}: scope (new or all open), severity,
 * match mode (at-or-above or exact) and maximum allowed issue count.
 */
@Component({
  selector: 'app-quality-gate-editor',
  imports: [IconComponent],
  templateUrl: './quality-gate-editor.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QualityGateEditorComponent {
  readonly policy = input.required<QualityGatePolicy>();
  readonly disabled = input(false);
  readonly policyChange = output<QualityGatePolicy>();

  protected readonly scopes = QUALITY_GATE_SCOPES;
  protected readonly severities = QUALITY_GATE_SEVERITIES;
  protected readonly matches = QUALITY_GATE_MATCHES;
  protected readonly maxIssuesLimit = MAX_QUALITY_GATE_ISSUES;
  protected readonly maxConditionsLimit = MAX_QUALITY_GATE_CONDITIONS;

  protected readonly validationError = computed(() => validateQualityGatePolicy(this.policy()));
  protected readonly canAdd = computed(
    () => !this.disabled() && this.policy().conditions.length < MAX_QUALITY_GATE_CONDITIONS,
  );

  protected addCondition(): void {
    const next = nextAvailableQualityGateCondition(this.policy().conditions);
    this.emit([...this.policy().conditions, next]);
  }

  protected removeCondition(index: number): void {
    this.emit(this.policy().conditions.filter((_, i) => i !== index));
  }

  protected setScope(index: number, scope: string): void {
    this.updateCondition(index, { scope: scope as QualityGateScope });
  }

  protected setSeverity(index: number, severity: string): void {
    this.updateCondition(index, { severity: severity as Severity });
  }

  protected setMatch(index: number, match: string): void {
    this.updateCondition(index, { match: match as QualityGateSeverityMatch });
  }

  protected setMaxIssues(index: number, raw: string): void {
    const trimmed = raw.trim();
    const maxIssues = trimmed.length === 0 ? Number.NaN : Number(trimmed);
    this.updateCondition(index, { maxIssues });
  }

  protected maxIssuesValue(condition: QualityGateCondition): string {
    return Number.isFinite(condition.maxIssues) ? String(condition.maxIssues) : '';
  }

  private updateCondition(index: number, patch: Partial<QualityGateCondition>): void {
    this.emit(
      this.policy().conditions.map((condition, i) =>
        i === index ? { ...condition, ...patch } : condition,
      ),
    );
  }

  private emit(conditions: readonly QualityGateCondition[]): void {
    this.policyChange.emit({ conditions });
  }
}
