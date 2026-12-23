import { SEVERITIES, Severity } from './analysis.model';

/** Which issues a quality gate condition counts. */
export type QualityGateScope = 'New' | 'Open';

/** How a quality gate condition matches finding severities. */
export type QualityGateSeverityMatch = 'AtOrAbove' | 'Exact';

/** What a quality gate condition counts: code issues, code smells, security hotspots, dependency advisories or all (ADR 0057). */
export type QualityGateCategory = 'All' | 'Code' | 'CodeSmells' | 'Hotspots' | 'Advisories';

/** One threshold in a {@link QualityGatePolicy}. */
export interface QualityGateCondition {
  /** Missing means `All`, how conditions worked before advisories were separated. */
  readonly category?: QualityGateCategory;
  readonly scope: QualityGateScope;
  readonly severity: Severity;
  readonly match: QualityGateSeverityMatch;
  readonly maxIssues: number;
}

/** Which code a coverage condition measures: all of it, or the lines changed since the baseline. */
export type CoverageScope = 'Overall' | 'New';

/** What a coverage condition counts. */
export type CoverageMetric = 'Lines' | 'Branches';

/** A minimum coverage: fails when coverage is below `minPercent` (ADR 0051). */
export interface CoverageCondition {
  readonly scope: CoverageScope;
  readonly metric: CoverageMetric;
  readonly minPercent: number;
}

/** Configurable quality gate: all conditions must hold for an analysis to pass. */
export interface QualityGatePolicy {
  readonly conditions: readonly QualityGateCondition[];
  /** Minimum coverage conditions; missing or null for none. */
  readonly coverage?: readonly CoverageCondition[] | null;
}

/** The policy's coverage conditions, never null. */
export function coverageConditions(policy: QualityGatePolicy): readonly CoverageCondition[] {
  return policy.coverage ?? [];
}

/** One per scope and metric. */
export const MAX_COVERAGE_CONDITIONS = 4;

export const COVERAGE_SCOPES: readonly { readonly value: CoverageScope; readonly label: string }[] =
  [
    { value: 'New', label: 'New code' },
    { value: 'Overall', label: 'Overall' },
  ];

export const COVERAGE_METRICS: readonly {
  readonly value: CoverageMetric;
  readonly label: string;
}[] = [
  { value: 'Lines', label: 'line coverage' },
  { value: 'Branches', label: 'branch coverage' },
];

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

export const QUALITY_GATE_CATEGORIES: readonly {
  readonly value: QualityGateCategory;
  readonly label: string;
}[] = [
  { value: 'Code', label: 'Code issues' },
  { value: 'CodeSmells', label: 'Code smells' },
  { value: 'Hotspots', label: 'Security hotspots' },
  { value: 'Advisories', label: 'Dependency advisories' },
  { value: 'All', label: 'All issues' },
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

function conditionKey(condition: QualityGateCondition): string {
  return `${condition.category ?? 'All'}:${condition.scope}:${condition.severity}:${effectiveMatch(condition)}`;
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

    const key = conditionKey(condition);
    if (seen.has(key)) {
      return 'Each condition must target a distinct category, scope and severity combination.';
    }
    seen.add(key);
  }

  const coverage = coverageConditions(policy);
  if (coverage.length > MAX_COVERAGE_CONDITIONS) {
    return `At most ${MAX_COVERAGE_CONDITIONS} coverage conditions are allowed.`;
  }

  const seenCoverage = new Set<string>();
  for (const condition of coverage) {
    if (
      !Number.isFinite(condition.minPercent) ||
      condition.minPercent < 0 ||
      condition.minPercent > 100
    ) {
      return 'Minimum coverage must be a percentage between 0 and 100.';
    }

    const key = `${condition.scope}:${condition.metric}`;
    if (seenCoverage.has(key)) {
      return 'Each coverage condition must measure a distinct scope and metric.';
    }
    seenCoverage.add(key);
  }

  return null;
}

export function sameQualityGatePolicy(a: QualityGatePolicy, b: QualityGatePolicy): boolean {
  const coverageA = coverageConditions(a);
  const coverageB = coverageConditions(b);
  if (a.conditions.length !== b.conditions.length || coverageA.length !== coverageB.length) {
    return false;
  }
  const sameCoverage = coverageA.every((left, index) => {
    const right = coverageB[index];
    return (
      left.scope === right.scope &&
      left.metric === right.metric &&
      left.minPercent === right.minPercent
    );
  });
  return (
    sameCoverage &&
    a.conditions.every((left, index) => {
      const right = b.conditions[index];
      return (
        (left.category ?? 'All') === (right.category ?? 'All') &&
        left.scope === right.scope &&
        left.severity === right.severity &&
        left.match === right.match &&
        left.maxIssues === right.maxIssues
      );
    })
  );
}

function describeSeverity(condition: QualityGateCondition): string {
  const severity = condition.severity.toLowerCase();
  if (condition.match !== 'AtOrAbove') return `${severity} only`;
  if (condition.severity === 'Critical') return 'critical';
  return condition.severity === 'High' ? 'critical or high' : `${severity} or higher`;
}

const CATEGORY_NOUNS: Readonly<Record<QualityGateCategory, string>> = {
  All: 'issues',
  Code: 'code issues',
  CodeSmells: 'code smells',
  Hotspots: 'security hotspots',
  Advisories: 'dependency advisories',
};

export function describeQualityGateCondition(condition: QualityGateCondition): string {
  const scope = condition.scope === 'New' ? 'New' : 'Open';
  const noun = CATEGORY_NOUNS[condition.category ?? 'All'];
  return `${scope} ${describeSeverity(condition)} ${noun} ≤ ${condition.maxIssues}`;
}

export function describeCoverageCondition(condition: CoverageCondition): string {
  const scope = condition.scope === 'New' ? 'New-code' : 'Overall';
  const metric = condition.metric === 'Branches' ? 'branch' : 'line';
  return `${scope} ${metric} coverage ≥ ${condition.minPercent}%`;
}

/** Every condition of the policy, issue conditions first, as text. */
export function describeQualityGatePolicy(policy: QualityGatePolicy): string[] {
  return [
    ...policy.conditions.map(describeQualityGateCondition),
    ...coverageConditions(policy).map(describeCoverageCondition),
  ];
}

/** The first scope and metric not used yet, at 80%. */
export function nextAvailableCoverageCondition(
  existing: readonly CoverageCondition[],
): CoverageCondition {
  const used = new Set(existing.map((c) => `${c.scope}:${c.metric}`));
  for (const scope of ['New', 'Overall'] as const) {
    for (const metric of ['Lines', 'Branches'] as const) {
      if (!used.has(`${scope}:${metric}`)) {
        return { scope, metric, minPercent: 80 };
      }
    }
  }
  return { scope: 'New', metric: 'Lines', minPercent: 80 };
}

/** Picks the first unused condition combination so adding a row avoids immediate duplicates. */
export function nextAvailableQualityGateCondition(
  existing: readonly QualityGateCondition[],
): QualityGateCondition {
  const used = new Set(existing.map(conditionKey));
  const scopes: readonly QualityGateScope[] = ['New', 'Open'];
  const matches: readonly QualityGateSeverityMatch[] = ['AtOrAbove', 'Exact'];
  // Conditions without a category count everything, as before: new ones pick a side.
  const categories: readonly QualityGateCategory[] = [
    'Code',
    'CodeSmells',
    'Hotspots',
    'Advisories',
  ];
  const candidates = scopes.flatMap((scope) =>
    SEVERITIES.flatMap((severity) =>
      matches.flatMap((match) =>
        categories.map((category): QualityGateCondition => ({
          scope,
          severity,
          match: severity === 'Critical' ? 'AtOrAbove' : match,
          maxIssues: 0,
          category,
        })),
      ),
    ),
  );
  return (
    candidates.find((candidate) => !used.has(conditionKey(candidate))) ?? {
      scope: 'New',
      severity: 'Medium',
      match: 'AtOrAbove',
      maxIssues: 0,
      category: 'Code',
    }
  );
}
