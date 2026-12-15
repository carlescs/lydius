import { Severity } from '../../../models/analysis.model';

/** Package ecosystems, named as in OSV. */
export type Ecosystem = 'NuGet' | 'npm' | 'Maven';

/** Every ecosystem, in the order the dependencies page lists them. */
export const ECOSYSTEMS: readonly Ecosystem[] = ['npm', 'NuGet', 'Maven'];

/** Where a package comes from, as people know it. */
export const ECOSYSTEM_LABELS: Readonly<Record<Ecosystem, string>> = {
  npm: 'npm',
  NuGet: 'NuGet',
  Maven: 'Maven',
};

/** An advisory affecting a dependency: one SCA finding of the same analysis. */
export interface DependencyAdvisory {
  readonly id: string;
  readonly severity: Severity;
  readonly findingId: number;
}

/** One package from a lockfile, as found by an analysis. */
export interface DependencyItem {
  readonly id: number;
  readonly ecosystem: Ecosystem;
  readonly name: string;
  readonly version: string;
  readonly isDirect: boolean;
  readonly manifestPath: string;
  /** Ids of the dependencies (of the same lockfile) this one depends on. */
  readonly dependsOn: readonly number[];
  /** Most severe first. */
  readonly advisories: readonly DependencyAdvisory[];
  /** Cached package description from its public registry, when available. */
  readonly description?: string | null;
}

/**
 * `GET /api/analyses/{id}/dependencies`, ordered by lockfile and name. `hasGraph` is false when the
 * CLI uploaded no links between dependencies (older CLIs), so no tree below the direct ones.
 */
export interface DependencyList {
  readonly items: readonly DependencyItem[];
  readonly hasGraph: boolean;
  readonly pendingMetadata?: boolean;
}

/** How the dependencies page shows them. */
export type DependencyView = 'grid' | 'tree' | 'graph';

/** Grid order: by package name, or most severe advisory first. */
export type DependencySort = 'name' | 'severity';

/** The dependencies page's filter, kept in the query string. */
export interface DependencyFilter {
  /** Only packages from this ecosystem. */
  readonly ecosystem?: Ecosystem;
  /** Part of a package name, ignoring case. */
  readonly query?: string;
  /** Only this lockfile. */
  readonly lockfile?: string;
  /** Only packages with advisories. */
  readonly vulnerableOnly: boolean;
}
