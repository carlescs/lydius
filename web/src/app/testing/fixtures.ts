import { AnalysisSummary } from '../models/analysis.model';
import { CurrentUser } from '../models/session.model';

/** Builds an analysis summary for specs; override what the test cares about. */
export function analysisSummary(overrides: Partial<AnalysisSummary> = {}): AnalysisSummary {
  return {
    id: 'a1',
    branchId: 'b1',
    branchName: 'main',
    commitSha: '0123456789abcdef',
    createdAt: '2026-11-30T10:00:00Z',
    gate: 'Passed',
    gateReason: 'No new critical or high issues.',
    newIssues: 0,
    existingIssues: 3,
    fixedIssues: 0,
    baselineAnalysisId: null,
    ...overrides,
  };
}

/** Builds a signed-in user for specs. */
export function currentUser(overrides: Partial<CurrentUser> = {}): CurrentUser {
  return { id: 'u1', userName: 'ada', displayName: 'Ada', isAdmin: true, ...overrides };
}
