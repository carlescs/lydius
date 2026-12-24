import { PagedResult, Severity } from '../../../models/analysis.model';
import { AffectedProject } from '../../home/models/overview.model';

/** Which advisories the list shows: those open on a project's main branch, or every synced one (ADR 0085). */
export type AdvisoryScope = 'projects' | 'all';

export const ADVISORY_SCOPES: readonly { readonly scope: AdvisoryScope; readonly label: string }[] =
  [
    { scope: 'projects', label: 'Affecting my projects' },
    { scope: 'all', label: 'All advisories' },
  ];

/** An advisory as open in one project. */
export interface AffectedProjectDetail extends AffectedProject {
  /** The lockfile or image that brings the package. */
  readonly filePath: string;
  /** The affected package, once per installed version. */
  readonly packages: readonly { readonly name: string; readonly version: string }[];
}

/** Package ecosystems, as the API serializes them. */
export type Ecosystem = 'NuGet' | 'npm' | 'Maven';

export const ECOSYSTEMS: readonly Ecosystem[] = ['npm', 'NuGet', 'Maven'];

/** A package an advisory affects. */
export interface AdvisoryPackageRef {
  readonly ecosystem: Ecosystem;
  readonly name: string;
}

/** One advisory in the list. */
export interface AdvisoryListItem {
  readonly id: string;
  readonly summary: string | null;
  readonly severity: Severity;
  readonly aliases: readonly string[];
  readonly published: string | null;
  readonly modified: string;
  readonly withdrawn: string | null;
  readonly packages: readonly AdvisoryPackageRef[];
  /** The projects it is open in, on their main branch, by name. */
  readonly affected: readonly AffectedProjectDetail[];
}

/** One event of an affected range; exactly one property is set. */
export interface AdvisoryRangeEvent {
  readonly introduced: string | null;
  readonly fixed: string | null;
  readonly lastAffected: string | null;
  readonly limit: string | null;
}

/** One affected version range. */
export interface AdvisoryRange {
  readonly type: string;
  readonly events: readonly AdvisoryRangeEvent[];
}

/** One affected package with its affected version ranges. */
export interface AdvisoryPackageDetail {
  readonly ecosystem: Ecosystem;
  readonly name: string;
  readonly ranges: readonly AdvisoryRange[];
  readonly versions: readonly string[];
}

/** Full detail of one advisory. */
export interface AdvisoryDetail {
  readonly id: string;
  readonly summary: string | null;
  readonly severity: Severity;
  readonly aliases: readonly string[];
  readonly published: string | null;
  readonly modified: string;
  readonly withdrawn: string | null;
  readonly packages: readonly AdvisoryPackageDetail[];
  /** The projects it is open in, on their main branch, by name. */
  readonly affected: readonly AffectedProjectDetail[];
}

/** A page of advisories. */
export type AdvisoryPage = PagedResult<AdvisoryListItem>;

/** Sort options of the advisory list, as the API accepts them. */
export const ADVISORY_SORT_OPTIONS = [
  { value: 'severity', label: 'Severity' },
  { value: 'published', label: 'Published' },
  { value: 'modified', label: 'Modified' },
  { value: 'id', label: 'Id' },
] as const;

export type AdvisorySort = (typeof ADVISORY_SORT_OPTIONS)[number]['value'];

export type SortDir = 'asc' | 'desc';

/** Default direction when switching to a sort column. */
export function defaultSortDir(sort: AdvisorySort): SortDir {
  return sort === 'id' ? 'asc' : 'desc';
}
