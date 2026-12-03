import { AnalysisSummary, Severity } from '../../../models/analysis.model';

export type FindingKind = 'Sast' | 'Sca' | 'Secret';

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
}

/** Counts over all of an analysis's findings, whatever the filter: they feed the filter controls. */
export interface FindingFacets {
  readonly severities: readonly { readonly severity: Severity; readonly count: number }[];
  readonly rules: readonly { readonly ruleId: string; readonly count: number }[];
  readonly newCount: number;
  readonly total: number;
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
  readonly page: number;
}

/** Lines of the file around a finding, as the CLI uploaded them (secrets masked). */
export interface CodeSnippet {
  /** Line number of the snippet's first line in the file. */
  readonly startLine: number;
  readonly text: string;
}

/** `GET /api/analyses/{id}/findings/{findingId}`: one finding with the code it points at. */
export interface FindingDetail {
  readonly finding: FindingItem;
  /** Last line of the finding, when it spans several. */
  readonly endLine: number | null;
  /** Null when the finding has no line (dependencies), or the CLI did not upload code. */
  readonly snippet: CodeSnippet | null;
  readonly analysis: AnalysisSummary;
  readonly projectId: string;
  readonly projectName: string;
}
