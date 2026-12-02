import { AnalysisSummary } from '../../../models/analysis.model';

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
}
