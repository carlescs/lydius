import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Severity } from '../../models/analysis.model';
import {
  COVERAGE_METRICS,
  COVERAGE_SCOPES,
  CoverageCondition,
  CoverageMetric,
  CoverageScope,
  coverageConditions,
  MAX_COVERAGE_CONDITIONS,
  MAX_QUALITY_GATE_CONDITIONS,
  MAX_QUALITY_GATE_ISSUES,
  nextAvailableCoverageCondition,
  nextAvailableQualityGateCondition,
  QUALITY_GATE_CATEGORIES,
  QUALITY_GATE_MATCHES,
  QUALITY_GATE_SCOPES,
  QUALITY_GATE_SEVERITIES,
  QualityGateCategory,
  QualityGateCondition,
  QualityGatePolicy,
  QualityGateScope,
  QualityGateSeverityMatch,
  validateQualityGatePolicy,
} from '../../models/quality-gate.model';
import { IconComponent } from '../icon/icon.component';

/**
 * Edits the conditions of a {@link QualityGatePolicy}: issue conditions (scope, severity, match
 * mode and maximum allowed issue count) and minimum coverage conditions (scope, metric and
 * minimum percentage; ADR 0051).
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

  protected readonly categories = QUALITY_GATE_CATEGORIES;
  protected readonly scopes = QUALITY_GATE_SCOPES;
  protected readonly severities = QUALITY_GATE_SEVERITIES;
  protected readonly matches = QUALITY_GATE_MATCHES;
  protected readonly maxIssuesLimit = MAX_QUALITY_GATE_ISSUES;
  protected readonly maxConditionsLimit = MAX_QUALITY_GATE_CONDITIONS;

  protected readonly coverageScopes = COVERAGE_SCOPES;
  protected readonly coverageMetrics = COVERAGE_METRICS;

  protected readonly coverage = computed(() => coverageConditions(this.policy()));
  protected readonly validationError = computed(() => validateQualityGatePolicy(this.policy()));
  protected readonly canAdd = computed(
    () => !this.disabled() && this.policy().conditions.length < MAX_QUALITY_GATE_CONDITIONS,
  );
  protected readonly canAddCoverage = computed(
    () => !this.disabled() && this.coverage().length < MAX_COVERAGE_CONDITIONS,
  );

  protected addCondition(): void {
    const next = nextAvailableQualityGateCondition(this.policy().conditions);
    this.emit([...this.policy().conditions, next]);
  }

  protected addCoverageCondition(): void {
    this.emitCoverage([...this.coverage(), nextAvailableCoverageCondition(this.coverage())]);
  }

  protected removeCoverageCondition(index: number): void {
    this.emitCoverage(this.coverage().filter((_, i) => i !== index));
  }

  protected setCoverageScope(index: number, scope: string): void {
    this.updateCoverage(index, { scope: scope as CoverageScope });
  }

  protected setCoverageMetric(index: number, metric: string): void {
    this.updateCoverage(index, { metric: metric as CoverageMetric });
  }

  protected setMinPercent(index: number, raw: string): void {
    const trimmed = raw.trim();
    this.updateCoverage(index, { minPercent: trimmed.length === 0 ? Number.NaN : Number(trimmed) });
  }

  protected minPercentValue(condition: CoverageCondition): string {
    return Number.isFinite(condition.minPercent) ? String(condition.minPercent) : '';
  }

  protected removeCondition(index: number): void {
    this.emit(this.policy().conditions.filter((_, i) => i !== index));
  }

  protected setCategory(index: number, category: string): void {
    this.updateCondition(index, { category: category as QualityGateCategory });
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

  private updateCoverage(index: number, patch: Partial<CoverageCondition>): void {
    this.emitCoverage(
      this.coverage().map((condition, i) => (i === index ? { ...condition, ...patch } : condition)),
    );
  }

  private emit(conditions: readonly QualityGateCondition[]): void {
    this.policyChange.emit({ conditions, coverage: this.policy().coverage ?? null });
  }

  private emitCoverage(coverage: readonly CoverageCondition[]): void {
    this.policyChange.emit({
      conditions: this.policy().conditions,
      coverage: coverage.length > 0 ? coverage : null,
    });
  }
}
