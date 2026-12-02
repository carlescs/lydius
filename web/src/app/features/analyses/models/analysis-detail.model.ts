import { AnalysisSummary } from '../../../models/analysis.model';

/** `GET /api/analyses/{id}`: an analysis with its project and the baseline it was compared with. */
export interface AnalysisDetail {
  readonly analysis: AnalysisSummary;
  readonly projectId: string;
  readonly projectName: string;
  readonly baselineBranch: string | null;
  readonly baselineCommitSha: string | null;
}
