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
}

/** A page of results: `GET …?page=2&pageSize=50`. Pages start at 1. */
export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly total: number;
  readonly page: number;
  readonly pageSize: number;
}
