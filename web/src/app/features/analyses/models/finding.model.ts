import { AnalysisSummary, Severity } from '../../../models/analysis.model';

export type FindingKind = 'Sast' | 'Sca' | 'Secret';

/** Why an issue is dismissed: the rule is wrong here, or the team accepts the issue. */
export type DismissalReason = 'FalsePositive' | 'WontFix';

/** A dismissed issue: left out of open issues and the quality gate from the branch's next scan on. */
export interface IssueDismissal {
  readonly reason: DismissalReason;
  readonly comment: string | null;
  /** A user name, or `admin key`. */
  readonly by: string;
  readonly at: string;
}

/** Whether the findings list shows dismissed findings: none (default), all of them, or only those. */
export type DismissedFilter = 'show' | 'only';

/** One finding of an analysis. `isNew` means it was not in the baseline. */
export interface FindingItem {
  readonly id: number;
  readonly fingerprint: string;
  readonly ruleId: string;
  readonly kind: FindingKind;
  readonly severity: Severity;
  readonly filePath: string;
  readonly line: number | null;
  readonly message: string;
  readonly helpUri: string | null;
  readonly isNew: boolean;
  /** Set when the finding's issue is dismissed on the analysis's branch. */
  readonly dismissal?: IssueDismissal | null;
}

/**
 * Counts over all of an analysis's findings, whatever the filter: they feed the filter controls. Severities, rules and
 * `newCount` leave dismissed findings out; `total` counts them.
 */
export interface FindingFacets {
  readonly severities: readonly { readonly severity: Severity; readonly count: number }[];
  readonly rules: readonly { readonly ruleId: string; readonly count: number }[];
  readonly newCount: number;
  readonly total: number;
  readonly dismissedCount: number;
}

/** `GET /api/analyses/{id}/findings`: one page of filtered findings plus facets. */
export interface FindingsPage {
  readonly items: readonly FindingItem[];
  readonly total: number;
  readonly page: number;
  readonly pageSize: number;
  readonly facets: FindingFacets;
}

/** Findings filter, mirrored in the page's query string. Empty values mean "any". */
export interface FindingFilter {
  readonly severity?: Severity;
  readonly ruleId?: string;
  readonly newOnly: boolean;
  readonly dismissed?: DismissedFilter;
  readonly page: number;
}

/** Lines of the file around a finding, as the CLI uploaded them (secrets masked). */
export interface CodeSnippet {
  /** Line number of the snippet's first line in the file. */
  readonly startLine: number;
  readonly text: string;
}

/** A package in a dependency path. `version` is null for a local project (a NuGet project reference). */
export interface PackageRef {
  readonly name: string;
  readonly version: string | null;
}

/** One decision point that adds 1 to a member's cyclomatic complexity. */
export interface ComplexityPoint {
  readonly kind: string;
  readonly line: number;
  readonly column: number | null;
}

/** How a member's cyclomatic complexity was calculated: 1 + each decision point, vs maximum. */
export interface ComplexityBreakdown {
  readonly complexity: number;
  readonly maximum: number;
  readonly points: readonly ComplexityPoint[];
}

/** `GET /api/analyses/{id}/findings/{findingId}`: one finding with the code it points at. */
export interface FindingDetail {
  readonly finding: FindingItem;
  /** Last line of the finding, when it spans several. */
  readonly endLine: number | null;
  /** Null when the finding has no line (dependencies), or the CLI did not upload code. */
  readonly snippet: CodeSnippet | null;
  /**
   * For a vulnerable dependency, how it gets into the project: each path goes from a direct
   * dependency (or local project) to the vulnerable package, shortest first. Empty for other
   * findings, and for scans by CLI versions that did not report paths.
   */
  readonly dependencyPaths: readonly (readonly PackageRef[])[];
  readonly analysis: AnalysisSummary;
  readonly projectId: string;
  readonly projectName: string;
  /** For cyclomatic complexity findings, how the score was calculated. */
  readonly complexity?: ComplexityBreakdown | null;
}
