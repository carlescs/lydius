import { CoverageTotals } from '../../../models/analysis.model';

/** How the coverage tab sorts files. */
export type CoverageSort = 'Uncovered' | 'Coverage' | 'New' | 'Path';

export const COVERAGE_SORTS: readonly { readonly value: CoverageSort; readonly label: string }[] = [
  { value: 'Uncovered', label: 'Most uncovered lines' },
  { value: 'Coverage', label: 'Lowest coverage' },
  { value: 'New', label: 'Most uncovered new lines' },
  { value: 'Path', label: 'Path' },
];

/** The coverage tab's filter, kept in the query string. */
export interface CoverageFilter {
  /** Part of the path, any case. */
  readonly file?: string;
  /** Only files with lines that changed since the baseline. */
  readonly newOnly: boolean;
  readonly sort: CoverageSort;
  readonly page: number;
}

/** One file of an analysis's coverage. */
export interface CoverageFileItem {
  readonly path: string;
  readonly coverableLines: number;
  readonly coveredLines: number;
  readonly branches: number;
  readonly coveredBranches: number;
  /** Coverable lines that changed since the baseline; 0 when none did or it is unknown. */
  readonly newCoverableLines: number;
  readonly newCoveredLines: number;
  readonly linePercent: number | null;
  readonly newLinePercent: number | null;
}

/** `GET /api/analyses/{id}/coverage`: the analysis's coverage and a page of its files. */
export interface CoverageFilesPage {
  readonly coverage: CoverageTotals | null;
  readonly newCodeKnown: boolean;
  readonly items: readonly CoverageFileItem[];
  readonly total: number;
  readonly page: number;
  readonly pageSize: number;
}

/**
 * `GET /api/analyses/{id}/coverage/file?path=`: one file's coverable lines, each
 * `[line, hits]` or `[line, hits, branches, coveredBranches]`.
 */
export interface CoverageFileDetail {
  readonly file: CoverageFileItem;
  readonly lines: readonly (readonly number[])[];
  readonly changedLines: readonly number[];
  /** Uncovered lines as ranges ("12–18, 40"), empty when all are covered. */
  readonly uncovered: string;
}

/** Lines as ranges: [3, 4, 5, 9] → "3–5, 9". */
export function lineRanges(lines: readonly number[]): string {
  const sorted = [...new Set(lines)].sort((a, b) => a - b);
  const ranges: string[] = [];
  for (let i = 0; i < sorted.length;) {
    const start = sorted[i];
    let end = start;
    while (++i < sorted.length && sorted[i] === end + 1) {
      end = sorted[i];
    }
    ranges.push(start === end ? `${start}` : `${start}–${end}`);
  }
  return ranges.join(', ');
}
