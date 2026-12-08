import { SEVERITIES, Severity } from './analysis.model';

/** Which issues a quality gate condition counts. */
export type QualityGateScope = 'New' | 'Open';

/** How a quality gate condition matches finding severities. */
export type QualityGateSeverityMatch = 'AtOrAbove' | 'Exact';

/** One threshold in a {@link QualityGatePolicy}. */
export interface QualityGateCondition {
  readonly scope: QualityGateScope;
  readonly severity: Severity;
  readonly match: QualityGateSeverityMatch;
  readonly maxIssues: number;
}

/** Configurable quality gate: all conditions must hold for an analysis to pass. */
export interface QualityGatePolicy {
  readonly conditions: readonly QualityGateCondition[];
}

export const DEFAULT_QUALITY_GATE_POLICY: QualityGatePolicy = {
  conditions: [{ scope: 'New', severity: 'High', match: 'AtOrAbove', maxIssues: 0 }],
};

export const MAX_QUALITY_GATE_CONDITIONS = 50;
export const MAX_QUALITY_GATE_ISSUES = 1_000_000;

export const QUALITY_GATE_SCOPES: readonly {
  readonly value: QualityGateScope;
  readonly label: string;
}[] = [
  { value: 'New', label: 'New issues' },
  { value: 'Open', label: 'All open issues' },
];

export const QUALITY_GATE_MATCHES: readonly {
  readonly value: QualityGateSeverityMatch;
  readonly label: string;
}[] = [
  { value: 'AtOrAbove', label: 'or higher' },
  { value: 'Exact', label: 'only' },
];

export const QUALITY_GATE_SEVERITIES: readonly Severity[] = SEVERITIES;

function effectiveMatch(condition: QualityGateCondition): QualityGateSeverityMatch {
  return condition.severity === 'Critical' ? 'AtOrAbove' : condition.match;
}

/** Validates a policy; returns an error message or `null` when valid. */
export function validateQualityGatePolicy(policy: QualityGatePolicy): string | null {
  if (policy.conditions.length > MAX_QUALITY_GATE_CONDITIONS) {
    return `At most ${MAX_QUALITY_GATE_CONDITIONS} conditions are allowed.`;
  }

  const seen = new Set<string>();
  for (const condition of policy.conditions) {
    if (
      !Number.isInteger(condition.maxIssues) ||
      condition.maxIssues < 0 ||
      condition.maxIssues > MAX_QUALITY_GATE_ISSUES
    ) {
      return `Max allowed issues must be a whole number between 0 and ${MAX_QUALITY_GATE_ISSUES}.`;
    }

    const key = `${condition.scope}:${condition.severity}:${effectiveMatch(condition)}`;
    if (seen.has(key)) {
      return 'Each condition must target a distinct scope and severity combination.';
    }
    seen.add(key);
  }

  return null;
}

export function sameQualityGatePolicy(a: QualityGatePolicy, b: QualityGatePolicy): boolean {
  if (a.conditions.length !== b.conditions.length) {
    return false;
  }
  return a.conditions.every((left, index) => {
    const right = b.conditions[index];
    return (
      left.scope === right.scope &&
      left.severity === right.severity &&
      left.match === right.match &&
      left.maxIssues === right.maxIssues
    );
  });
}

export function describeQualityGateCondition(condition: QualityGateCondition): string {
  const scope = condition.scope === 'New' ? 'New' : 'Open';
  const severity =
    condition.match === 'AtOrAbove'
      ? condition.severity === 'Critical'
        ? 'critical'
        : condition.severity === 'High'
          ? 'critical or high'
          : `${condition.severity.toLowerCase()} or higher`
      : `${condition.severity.toLowerCase()} only`;
  return `${scope} ${severity} issues ≤ ${condition.maxIssues}`;
}

/** Picks the first unused condition combination so adding a row avoids immediate duplicates. */
export function nextAvailableQualityGateCondition(
  existing: readonly QualityGateCondition[],
): QualityGateCondition {
  const used = new Set(existing.map((c) => `${c.scope}:${c.severity}:${effectiveMatch(c)}`));
  const scopes: readonly QualityGateScope[] = ['New', 'Open'];
  const matches: readonly QualityGateSeverityMatch[] = ['AtOrAbove', 'Exact'];
  for (const scope of scopes) {
    for (const severity of SEVERITIES) {
      for (const match of matches) {
        const key = `${scope}:${severity}:${severity === 'Critical' ? 'AtOrAbove' : match}`;
        if (!used.has(key)) {
          return {
            scope,
            severity,
            match: severity === 'Critical' ? 'AtOrAbove' : match,
            maxIssues: 0,
          };
        }
      }
    }
  }
  return { scope: 'New', severity: 'Medium', match: 'AtOrAbove', maxIssues: 0 };
}
