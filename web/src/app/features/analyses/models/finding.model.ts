import { AnalysisSummary, Severity } from '../../../models/analysis.model';

export type FindingKind = 'Sast' | 'Sca' | 'Secret';

/** Why an issue is dismissed: the rule is wrong here, or the team accepts the issue. */
export type DismissalReason = 'FalsePositive' | 'WontFix';

/** A dismissed issue: left out of open issues, their counts and the quality gate. */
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
  /** The rule's group (ADR 0051), or "Dependencies", "Secrets", "ESLint" (ADR 0064), "Compiler" (ADR 0081) or "Other" when it has none (ADR 0058). */
  readonly ruleGroup?: string | null;
  /**
   * Set when other findings of the list have the same rule, severity and message: the server keeps them together,
   * and the table shows them as one issue with its places under it (ADR 0072).
   */
  readonly repeat?: FindingRepeat | null;
  /** True when the finding's rule marks security-sensitive code for review rather than a definite code issue. */
  readonly isSecurityHotspot?: boolean;
  /** True when the finding's rule reports a code smell (maintainability/design issue). */
  readonly isCodeSmell?: boolean;
}

/** One issue in several places of a findings list (ADR 0072). */
export interface FindingRepeat {
  /** Shared by the findings of the repeat, on every page of the list. */
  readonly key: string;
  /** How many findings of the whole list (or of the opened group) it holds. */
  readonly count: number;
  /** How many of those are new. */
  readonly newCount: number;
}

/**
 * Counts over all of an analysis's findings, whatever the filter: they feed the filter controls. Severities, rules and
 * `newCount` leave dismissed findings out; `total` counts them.
 */
export interface FindingFacets {
  readonly severities: readonly { readonly severity: Severity; readonly count: number }[];
  readonly rules: readonly {
    readonly ruleId: string;
    readonly count: number;
    readonly group?: string | null;
  }[];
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
  /** Set for a grouped list (and then `items` is empty): every group over the whole filtered list (ADR 0058). */
  readonly groups?: readonly FindingGroupSummary[] | null;
  /** How the list is grouped, or `none`; `groupBy=auto` is decided by the server. */
  readonly groupedBy?: FindingGroupBy | null;
}

/** A finding next to another in a list, and the analysis it belongs to. */
export interface FindingNeighbour {
  readonly id: number;
  readonly analysisId: string;
}

/** `GET /api/analyses/{id}/findings/{findingId}/neighbours`: all null when the list does not have the finding. */
export interface FindingNeighbours {
  /** Its place in the list, from 1. */
  readonly position: number | null;
  readonly total: number;
  readonly previous: FindingNeighbour | null;
  readonly next: FindingNeighbour | null;
}

/** One group header of a grouped list; its findings are fetched with `group` when it is opened. */
export interface FindingGroupSummary {
  readonly key: string;
  readonly label: string;
  readonly count: number;
  readonly worst: Severity;
  readonly newCount: number;
}

/**
 * Code issues, security hotspots and dependency advisories are listed apart (ADR 0057): advisories are the `Sca`
 * findings, hotspots are `Sast`/`Secret` findings marked as security hotspots, and code issues are the rest.
 */
export type FindingCategory = 'code' | 'code-smells' | 'hotspots' | 'advisories';

export const CODE_KINDS: readonly FindingKind[] = ['Sast', 'Secret'];
export const ADVISORY_KINDS: readonly FindingKind[] = ['Sca'];

export const kindsOf = (category: FindingCategory): readonly FindingKind[] =>
  category === 'advisories' ? ADVISORY_KINDS : CODE_KINDS;

/** The `hotspot` filter of a category; undefined for advisories, which are never hotspots. */
export const hotspotOf = (category: FindingCategory): boolean | undefined =>
  category === 'advisories' ? undefined : category === 'hotspots';

/** The `codeSmell` filter of a category; undefined where code smells are not told apart. */
export const codeSmellOf = (category: FindingCategory): boolean | undefined =>
  category === 'code' || category === 'code-smells' ? category === 'code-smells' : undefined;

/** Findings filter, mirrored in the page's query string. Empty values mean "any". */
export interface FindingFilter {
  /** Only these kinds; any when missing. Not part of the query string: the page's tab decides it. */
  readonly kinds?: readonly FindingKind[];
  /** True for security hotspots only, false for non-hotspots only; undefined for both. */
  readonly hotspot?: boolean;
  /** True for code smells only, false for non-code-smells only; undefined for both. */
  readonly codeSmell?: boolean;
  readonly severity?: Severity;
  readonly ruleId?: string;
  readonly newOnly: boolean;
  /** Only the issues that are not new: what the panels call existing. */
  readonly existingOnly?: boolean;
  readonly dismissed?: DismissedFilter;
  /** Only the issues that fail the quality gate (ADR 0070). */
  readonly blocking?: boolean;
  /** Text to find in the message, path or rule id. */
  readonly q?: string;
  /** `location` or `rule`; the default order (new, then severity) when missing. */
  readonly sort?: FindingSort;
  /** One level of groups, listed over the whole result; `auto` groups long lists by rule group. */
  readonly groupBy?: FindingGroupBy;
  /** With `groupBy`: only this group's findings. */
  readonly group?: string;
  readonly pageSize?: number;
  readonly page: number;
}

export type FindingSort = 'location' | 'rule';
export const FINDING_SORTS: readonly FindingSort[] = ['location', 'rule'];

/** How a list arranges findings: one level only (ADR 0058). `auto` picks by list length. */
export type FindingGroupBy = 'auto' | 'none' | 'ruleGroup' | 'rule' | 'file' | 'severity';
export const FINDING_GROUP_BYS: readonly FindingGroupBy[] = [
  'none',
  'ruleGroup',
  'rule',
  'file',
  'severity',
];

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

/** Query parameter parsers shared by the pages that list findings. */
/** `?blocking=`: true or false when set; the analysis page opens a failed analysis on its blocking issues when missing (ADR 0070). */
export const toBlocking = (value: unknown): boolean | undefined => {
  if (value === true || value === 'true') return true;
  return value === false || value === 'false' ? false : undefined;
};
export const toFindingSort = (value: unknown): FindingSort | undefined =>
  FINDING_SORTS.find((s) => s === value);
export const toFindingGroupBy = (value: unknown): FindingGroupBy =>
  FINDING_GROUP_BYS.find((g) => g === value) ?? 'auto';

/** The query parameters of a filter's list controls, `null` where the default applies. */
export const listQueryParams = (f: FindingFilter) => ({
  q: f.q || null,
  order: f.sort ?? null,
  groupBy: f.groupBy && f.groupBy !== 'auto' ? f.groupBy : null,
});
