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
}

/** One day (UTC, `yyyy-MM-dd`) of the home page's charts. */
export interface OverviewDay {
  readonly date: string;
  /** Findings of each project's latest main-branch analysis by the end of the day, summed. */
  readonly openIssues: number;
  /** Analyses of any branch made that day, by quality gate. */
  readonly passedAnalyses: number;
  readonly failedAnalyses: number;
}

export interface RecentAnalysis {
  readonly analysis: AnalysisSummary;
  readonly projectId: string;
  readonly projectName: string;
}

/** `GET /api/overview?days=30`: status across projects. */
export interface Overview {
  readonly days: number;
  readonly projects: readonly ProjectHealth[];
  /** Findings open on main branches, most severe first. */
  readonly severities: readonly SeverityCount[];
  readonly kinds: readonly { readonly kind: FindingKind; readonly count: number }[];
  /** Oldest first, ending today. */
  readonly trend: readonly OverviewDay[];
  /** Newest first, any project and branch. */
  readonly recentAnalyses: readonly RecentAnalysis[];
}

/** The time ranges the home page offers, in days. */
export const OVERVIEW_RANGES: readonly number[] = [7, 30, 90];
