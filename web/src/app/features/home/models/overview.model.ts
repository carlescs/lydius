import { AnalysisSummary, Severity } from '../../../models/analysis.model';
import { FindingKind } from '../../analyses/models/finding.model';

export interface SeverityCount {
  readonly severity: Severity;
  readonly count: number;
}

/** A project on the home page: its latest main-branch analysis and that analysis's findings. */
export interface ProjectHealth {
  readonly id: string;
  readonly name: string;
  readonly latestMainAnalysis: AnalysisSummary | null;
  /** Most severe first; severities without findings are left out. */
  readonly severities: readonly SeverityCount[];
  /** Its dependency advisories by severity (`severities` are code issues only; ADR 0057). */
  readonly advisorySeverities?: readonly SeverityCount[];
  /** Its security hotspots by severity. */
  readonly hotspotSeverities?: readonly SeverityCount[];
  /** Its code smells by severity. */
  readonly codeSmellSeverities?: readonly SeverityCount[];
}

/** One day (UTC, `yyyy-MM-dd`) of the home page's charts. */
export interface OverviewDay {
  readonly date: string;
  /** Findings of each project's latest main-branch analysis by the end of the day, summed. */
  readonly openIssues: number;
  /** Analyses of any branch made that day, by quality gate. */
  readonly passedAnalyses: number;
  readonly failedAnalyses: number;
  /** Dependency advisories open on main branches by the end of the day (`openIssues` are code issues). */
  readonly openAdvisories?: number;
  /** Security hotspots, likewise. */
  readonly openHotspots?: number;
  /** Code smells, likewise. */
  readonly openCodeSmells?: number;
}

export interface RecentAnalysis {
  readonly analysis: AnalysisSummary;
  readonly projectId: string;
  readonly projectName: string;
}

/** A project whose latest main-branch analysis has an advisory open. */
export interface AffectedProject {
  readonly projectId: string;
  readonly projectName: string;
  readonly analysisId: string;
  readonly findingId: number;
  /** The affected package and version, and the fixed versions. */
  readonly message: string;
  /** First reported by the project's latest scan. */
  readonly isNew: boolean;
  /** The lockfile or image that brings the package. */
  readonly filePath: string;
  /** The affected package, once per installed version. */
  readonly packages: readonly { readonly name: string; readonly version: string }[];
}

/** One advisory of the vulnerability feed. */
export interface VulnerabilityFeedItem {
  /** OSV id, e.g. `GHSA-xxxx-xxxx-xxxx`. */
  readonly advisoryId: string;
  readonly summary: string | null;
  readonly severity: Severity;
  /** When the advisory was published; null when unknown. */
  readonly published: string | null;
  /** The projects it is open in; empty when it affects none of them. */
  readonly affected: readonly AffectedProject[];
  /** The page that explains the advisory. */
  readonly helpUri?: string | null;
}

/** Which advisories the feed lists: every synced one, or those open on a project's main branch. */
export type FeedScope = 'all' | 'projects';

export const DEFAULT_FEED_SCOPE: FeedScope = 'projects';

/** `GET /api/overview?days=30`: status across projects. */
export interface Overview {
  readonly days: number;
  readonly projects: readonly ProjectHealth[];
  /** Code issues open on main branches, most severe first. */
  readonly severities: readonly SeverityCount[];
  /** Dependency advisories open on main branches, most severe first. */
  readonly advisorySeverities?: readonly SeverityCount[];
  readonly kinds: readonly { readonly kind: FindingKind; readonly count: number }[];
  /** Oldest first, ending today. */
  readonly trend: readonly OverviewDay[];
  /** Newest first, any project and branch. */
  readonly recentAnalyses: readonly RecentAnalysis[];
}

/** The time ranges the home page offers, in days. */
export const OVERVIEW_RANGES: readonly number[] = [7, 30, 90];
