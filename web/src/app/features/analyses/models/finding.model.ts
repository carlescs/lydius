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

/**
 * Which dismissed findings a list shows: those dismissed from the analysis's own findings (its page), or
 * every dismissed issue of its branch, also those it no longer reports (the project's issues tab).
 */
export type FindingScope = 'analysis' | 'branch';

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
  /**
   * Set when the finding belongs to another analysis than the one listed: a dismissed issue of the branch
   * that the listed analysis no longer reports, at the last analysis that did.
   */
  readonly analysisId?: string | null;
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

/**
 * Code issues and dependency advisories are listed apart (ADR 0057): advisories are the `Sca` findings, code issues
 * the rest.
 */
export type FindingCategory = 'code' | 'advisories';

export const CODE_KINDS: readonly FindingKind[] = ['Sast', 'Secret'];
export const ADVISORY_KINDS: readonly FindingKind[] = ['Sca'];

export const kindsOf = (category: FindingCategory): readonly FindingKind[] =>
  category === 'advisories' ? ADVISORY_KINDS : CODE_KINDS;

/** Findings filter, mirrored in the page's query string. Empty values mean "any". */
export interface FindingFilter {
  /** Only these kinds; any when missing. Not part of the query string: the page's tab decides it. */
  readonly kinds?: readonly FindingKind[];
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

/** One construct that adds to a member's complexity. */
export interface ComplexityPoint {
  readonly kind: string;
  readonly line: number;
  readonly column: number | null;
  readonly weight?: number;
}

/** How a member's complexity was calculated: base + each contributing point, vs maximum. */
export interface ComplexityBreakdown {
  readonly complexity: number;
  readonly maximum: number;
  readonly points: readonly ComplexityPoint[];
  readonly base?: number;
  readonly calculation?: string | null;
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
  /** For complexity findings, how the score was calculated. */
  readonly complexity?: ComplexityBreakdown | null;
}

/**
 * `GET /api/analyses/{id}/fixed/{findingId}`: a finding of the baseline that the analysis fixed, with
 * the code as it was and what stands in its place now (ADR 0041).
 */
export interface FixedFindingDetail {
  /** The baseline's finding. */
  readonly finding: FindingItem;
  readonly endLine: number | null;
  /** The code around the finding in the baseline; null when that scan uploaded none. */
  readonly before: CodeSnippet | null;
  /** What stands where that code was; null when the fixing scan uploaded none, or the file is gone. */
  readonly after: CodeSnippet | null;
  /** The fixing scan uploaded where the code is now, or that the file is gone. */
  readonly fixUploaded: boolean;
  readonly fileRemoved: boolean;
  /** The fixing analysis. */
  readonly analysis: AnalysisSummary;
  readonly baselineAnalysisId: string;
  readonly projectId: string;
  readonly projectName: string;
}
