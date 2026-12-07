import { AnalysisSummary, GateStatus, Severity } from '../../../models/analysis.model';
import { FindingKind } from '../../analyses/models/finding.model';

/** One recent main-branch analysis of a project, for the projects list's gate strip and sparkline. */
export interface ProjectTrendPoint {
  readonly analysisId: string;
  readonly createdAt: string;
  readonly gate: GateStatus;
  readonly openIssues: number;
  readonly newIssues: number;
  readonly fixedIssues: number;
}

/** A project as listed by `GET /api/projects`. One per repository. */
export interface ProjectSummary {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly createdAt: string;
  readonly branchCount: number;
  readonly activeBranchCount?: number;
  readonly latestMainAnalysis: AnalysisSummary | null;
  readonly severities?: readonly { readonly severity: Severity; readonly count: number }[];
  readonly kinds?: readonly { readonly kind: FindingKind; readonly count: number }[];
  readonly mainTrend?: readonly ProjectTrendPoint[];
  readonly activeMergeRequestCount?: number;
}

/** A branch of a project, with its most recent analysis. */
export interface BranchSummary {
  readonly id: string;
  readonly name: string;
  readonly isMain: boolean;
  readonly analysisCount: number;
  readonly latestAnalysis: AnalysisSummary | null;
}

/** A merge (pull) request of a project, grouped by `mergeRequestId`. */
export interface MergeRequestSummary {
  readonly id: string;
  readonly sourceBranch: string;
  readonly targetBranch: string;
  readonly title: string | null;
  readonly url: string | null;
  readonly analysisCount: number;
  readonly latestAnalysis: AnalysisSummary;
}

/** `GET /api/projects/{id}/merge-requests`. */
export interface MergeRequestList {
  readonly items: readonly MergeRequestSummary[];
  readonly totalCount: number;
  readonly effectiveWindowDays: number;
}

/** `GET /api/projects/{id}`: branches come main first, then most recently analyzed. */
export interface ProjectDetail {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly createdAt: string;
  readonly branches: readonly BranchSummary[];
  /** Ids of the rules turned off for this project (`GET /api/rules`); every other rule runs. */
  readonly disabledRules: readonly string[];
  /** The highest cyclomatic complexity a method may have before `csharp/cyclomatic-complexity` reports it. */
  readonly maxCyclomaticComplexity: number;
  readonly totalBranchCount?: number;
  readonly activeBranchWindowDays?: number | null;
  readonly effectiveBranchWindowDays?: number;
  readonly defaultBranchWindowDays?: number;
}

/** Limits of `maxCyclomaticComplexity`, as the server enforces them. */
export const MIN_CYCLOMATIC_COMPLEXITY = 1;
export const MAX_CYCLOMATIC_COMPLEXITY = 1000;

/** Limits of `activeBranchWindowDays`, as the server enforces them (`0` = show all). */
export const MIN_BRANCH_WINDOW_DAYS = 0;
export const MAX_BRANCH_WINDOW_DAYS = 3650;
export const DEFAULT_BRANCH_WINDOW_DAYS = 30;

/** Body of `POST /api/admin/projects`. The main branch defaults to `main`. */
export interface CreateProjectRequest {
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string | null;
}

/**
 * Body of `PATCH /api/admin/projects/{id}`: fields left out keep their value; `repoUrl: ''` removes it,
 * `disabledRules` replaces the rules turned off (`[]` turns every rule on), and `maxCyclomaticComplexity`
 * sets the highest complexity a method may have (1 to 1000).
 */
export interface UpdateProjectRequest {
  readonly name?: string;
  readonly repoUrl?: string;
  readonly mainBranch?: string;
  readonly disabledRules?: readonly string[];
  readonly maxCyclomaticComplexity?: number;
  readonly activeBranchWindowDays?: number;
  readonly clearActiveBranchWindowDays?: boolean;
}

/** Response of `PATCH /api/admin/projects/{id}`. */
export interface ProjectSettings {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly disabledRules: readonly string[];
  readonly maxCyclomaticComplexity: number;
  readonly activeBranchWindowDays?: number | null;
}

/** A project's CI token, returned once on creation and on rotation; the server keeps only its hash. */
export interface ProjectToken {
  readonly id: string;
  readonly name: string;
  readonly mainBranch: string;
  readonly token: string;
}

/** One analysis of `GET /api/branches/{id}/trend` (oldest first), with its findings per severity. */
export interface TrendPoint {
  readonly analysis: AnalysisSummary;
  /** Most severe first; severities without findings are left out. */
  readonly severities: readonly { readonly severity: Severity; readonly count: number }[];
}
