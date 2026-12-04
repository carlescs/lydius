import { AnalysisSummary, Severity } from '../../../models/analysis.model';

/** A project as listed by `GET /api/projects`. One per repository. */
export interface ProjectSummary {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly createdAt: string;
  readonly branchCount: number;
  readonly latestMainAnalysis: AnalysisSummary | null;
}

/** A branch of a project, with its most recent analysis. */
export interface BranchSummary {
  readonly id: string;
  readonly name: string;
  readonly isMain: boolean;
  readonly analysisCount: number;
  readonly latestAnalysis: AnalysisSummary | null;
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
}

/** Body of `POST /api/admin/projects`. The main branch defaults to `main`. */
export interface CreateProjectRequest {
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string | null;
}

/**
 * Body of `PATCH /api/admin/projects/{id}`: fields left out keep their value; `repoUrl: ''` removes it,
 * and `disabledRules` replaces the rules turned off (`[]` turns every rule on).
 */
export interface UpdateProjectRequest {
  readonly name?: string;
  readonly repoUrl?: string;
  readonly mainBranch?: string;
  readonly disabledRules?: readonly string[];
}

/** Response of `PATCH /api/admin/projects/{id}`. */
export interface ProjectSettings {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly disabledRules: readonly string[];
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
