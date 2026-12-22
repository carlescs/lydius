/** Gate result of an analysis, as computed by the server. */
export type GateStatus = 'Passed' | 'Failed';

/** Finding severity, least to most severe. */
export type Severity = 'Info' | 'Low' | 'Medium' | 'High' | 'Critical';

export const SEVERITIES: readonly Severity[] = ['Critical', 'High', 'Medium', 'Low', 'Info'];

/** One analysis (one CLI upload), as listed in projects, branches and histories. */
export interface AnalysisSummary {
  readonly id: string;
  readonly branchId: string;
  readonly branchName: string;
  readonly commitSha: string;
  readonly createdAt: string;
  readonly gate: GateStatus;
  readonly gateReason: string;
  /** New issues, not counting dismissed ones. */
  readonly newIssues: number;
  /** Issues also in the baseline, not counting dismissed ones. */
  readonly existingIssues: number;
  /** Of `newIssues`, the dependency advisories (ADR 0057); the rest are code issues and security hotspots. */
  readonly advisoryNewIssues: number;
  /** Of `existingIssues`, the dependency advisories. */
  readonly advisoryExistingIssues: number;
  /** Of `newIssues`, the security hotspots. */
  readonly hotspotNewIssues?: number;
  /** Of `existingIssues`, the security hotspots. */
  readonly hotspotExistingIssues?: number;
  /** Of `newIssues`, the code smells. */
  readonly codeSmellNewIssues?: number;
  /** Of `existingIssues`, the code smells. */
  readonly codeSmellExistingIssues?: number;
  /** New code issues: `newIssues` without advisories, security hotspots and code smells. */
  readonly codeNewIssues: number;
  /** Code issues also in the baseline. */
  readonly codeExistingIssues: number;
  readonly fixedIssues: number;
  /** Issues the analysis reports that are dismissed as false positive or won't fix: they do not count. */
  readonly dismissedIssues: number;
  readonly baselineAnalysisId: string | null;
  /** The merge (pull) request the scan was for; null for branch scans. */
  readonly mergeRequestId: string | null;
  /** That request's target branch, which the analysis was compared with. */
  readonly targetBranch: string | null;
  /** The merge (pull) request's title, when provided by the CLI. */
  readonly mergeRequestTitle: string | null;
  /** The merge (pull) request's web URL, when provided by the CLI. */
  readonly mergeRequestUrl: string | null;
  /** The scan's code coverage; null or missing when it uploaded none (ADR 0051). */
  readonly coverage?: CoverageTotals | null;
  /** Aggregate architecture metrics (coupling & cohesion); null when none were collected. */
  readonly architectureMetrics?: ArchitectureMetricsSummary | null;
  /**
   * The issue conditions of the quality gate it failed (ADR 0070); their issues are its blocking issues. Empty when
   * it passed, missing for analyses uploaded before the server kept them.
   */
  readonly gateFailures?: readonly GateFailure[] | null;
  /** Per-category fixed and dismissed counts, populated on detail endpoints. */
  readonly breakdown?: CategoryBreakdown | null;
}

/** Fixed and dismissed counts for one finding category. */
export interface CategoryCounts {
  readonly fixed: number;
  readonly dismissed: number;
}

/** Per-category fixed and dismissed counts for an analysis. */
export interface CategoryBreakdown {
  readonly code: CategoryCounts;
  readonly codeSmells: CategoryCounts;
  readonly hotspots: CategoryCounts;
  readonly advisories: CategoryCounts;
}

/** An issue condition of the quality gate that an analysis failed. */
export interface GateFailure {
  readonly scope: 'New' | 'Open';
  /** The severities it counted. */
  readonly severities: readonly Severity[];
  readonly category: 'All' | 'Code' | 'CodeSmells' | 'Hotspots' | 'Advisories';
  /** How many issues it counted, and how many it allowed. */
  readonly count: number;
  readonly maxIssues: number;
}

/**
 * How many issues block the gate, when that is known: the conditions can count the same issue, so only a single
 * failed condition gives an exact number.
 */
export const blockingCount = (a: AnalysisSummary): number | null =>
  a.gateFailures?.length === 1 ? a.gateFailures[0].count : null;

/** Whether the analysis can list its blocking issues: it failed issue conditions the server kept. */
export const hasBlockingIssues = (a: AnalysisSummary): boolean =>
  a.gate === 'Failed' && (a.gateFailures?.length ?? 0) > 0;

/** Where the blocking issues are listed: the advisories, hotspots or code smells tab when only that category failed (ADR 0057). */
export const blockingTab = (
  a: AnalysisSummary,
): 'findings' | 'code-smells' | 'hotspots' | 'advisories' => {
  if (a.gateFailures?.length) {
    if (a.gateFailures.every((f) => f.category === 'Advisories')) return 'advisories';
    if (a.gateFailures.every((f) => f.category === 'Hotspots')) return 'hotspots';
    if (a.gateFailures.every((f) => f.category === 'CodeSmells')) return 'code-smells';
  }
  return 'findings';
};

/**
 * Whether the blocking issues can be in several categories (ADR 0057): a failed condition counts all of them, or
 * the conditions count different ones. No single tab's category filter may then narrow the blocking list.
 */
export const blockingSpansCategories = (a: AnalysisSummary): boolean => {
  const categories = new Set((a.gateFailures ?? []).map((f) => f.category));
  return categories.has('All') || categories.size > 1;
};

/** Aggregate coupling and cohesion metrics of an analysis. */
export interface ArchitectureMetricsSummary {
  readonly moduleCount: number;
  readonly typeCount: number;
  readonly averageInstability: number;
  readonly averageDistance: number;
  readonly maxDistance: number;
  readonly maxCoupling: number;
  readonly maxLcom4: number;
  readonly lowCohesionTypes: number;
}

/** Coverage counts of an analysis, overall and on the lines changed since its baseline. */
export interface CoverageTotals {
  readonly coverableLines: number;
  readonly coveredLines: number;
  readonly branches: number;
  readonly coveredBranches: number;
  /** Null when the scan could not tell which lines changed (or had no baseline). */
  readonly newCoverableLines: number | null;
  readonly newCoveredLines: number | null;
  readonly newBranches: number | null;
  readonly newCoveredBranches: number | null;
  /** Percentages, one decimal; null when there is nothing to cover. */
  readonly linePercent: number | null;
  readonly branchPercent: number | null;
  readonly newLinePercent: number | null;
  readonly newBranchPercent: number | null;
}

/** A page of results: `GET …?page=2&pageSize=50`. Pages start at 1. */
export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly total: number;
  readonly page: number;
  readonly pageSize: number;
}
