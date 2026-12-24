import { AnalysisSummary, GateStatus, Severity } from '../../../models/analysis.model';
import { BranchRetentionRule } from '../../../models/branch-retention.model';
import { QualityGatePolicy } from '../../../models/quality-gate.model';
import { FindingKind } from '../../analyses/models/finding.model';
import { RuleSettings, RuleStates, SeverityOverrides } from '../../rules/models/rule.model';

/** A branch's name, marked when it is the main branch under another name ("trunk (main)", never "main (main)"). */
export const branchLabel = (branch: { readonly name: string; readonly isMain: boolean }): string =>
  branch.isMain && branch.name !== 'main' ? `${branch.name} (main)` : branch.name;

/** One recent main-branch analysis of a project, for the projects list's gate strip and sparkline. */
export interface ProjectTrendPoint {
  readonly analysisId: string;
  readonly createdAt: string;
  readonly gate: GateStatus;
  /** Code issues; the dependency advisories are counted in `advisoryIssues` (ADR 0057). */
  readonly openIssues: number;
  readonly newIssues: number;
  readonly fixedIssues: number;
  readonly advisoryIssues?: number;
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
  /** Code issues of the latest main analysis by severity, most severe first. */
  readonly severities?: readonly { readonly severity: Severity; readonly count: number }[];
  /** Its dependency advisories by severity. */
  readonly advisorySeverities?: readonly { readonly severity: Severity; readonly count: number }[];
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
  /** Rules the project turned on or off (rule id → state); the others inherit (ADR 0069). */
  readonly ruleStates: RuleStates;
  /** The project's rule parameter values (rule id → parameter → value); missing ones take the default. */
  readonly ruleSettings: RuleSettings;
  readonly totalBranchCount?: number;
  readonly activeBranchWindowDays?: number | null;
  readonly effectiveBranchWindowDays?: number;
  readonly defaultBranchWindowDays?: number;
  readonly qualityGate?: QualityGatePolicy | null;
  readonly effectiveQualityGate?: QualityGatePolicy;
  readonly defaultQualityGate?: QualityGatePolicy;
  /** Severities the project gives rules (rule id → severity); they win over the server-wide ones (ADR 0048). */
  readonly severityOverrides?: SeverityOverrides;
  /** The server-wide severity overrides, which rules the project leaves out inherit. */
  readonly defaultSeverityOverrides?: SeverityOverrides;
  /** Globs of paths left out of the analysis: not scanned, their findings dropped (ADR 0060). */
  readonly analysisExclusions?: readonly string[];
  /** Globs of paths left out of code coverage only (ADR 0060). */
  readonly coverageExclusions?: readonly string[];
  /** The project's branch removal rules (ADR 0061); null inherits the server's. */
  readonly branchRetentionRules?: readonly BranchRetentionRule[] | null;
  /** The server's branch removal rules. */
  readonly defaultBranchRetentionRules?: readonly BranchRetentionRule[];
  /** The server-wide rule states, which rules the project leaves out inherit (ADR 0069). */
  readonly defaultRuleStates?: RuleStates;
}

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
 * `ruleStates` replaces the rules the project turns on or off (a rule left out inherits; ADR 0069), and `ruleSettings` replaces the
 * rule parameter values, checked against the parameters the plugins declare. `severityOverrides` replaces the
 * project's severity overrides: a rule left out inherits the server-wide one (ADR 0048).
 * `analysisExclusions` and `coverageExclusions` replace the project's path globs (`[]` leaves nothing out; ADR 0060).
 */
export interface UpdateProjectRequest {
  readonly name?: string;
  readonly repoUrl?: string;
  readonly mainBranch?: string;
  readonly ruleStates?: RuleStates;
  readonly ruleSettings?: RuleSettings;
  readonly activeBranchWindowDays?: number;
  readonly clearActiveBranchWindowDays?: boolean;
  readonly qualityGate?: QualityGatePolicy;
  readonly clearQualityGate?: boolean;
  readonly severityOverrides?: SeverityOverrides;
  readonly analysisExclusions?: readonly string[];
  readonly coverageExclusions?: readonly string[];
  /** Replaces the project's branch removal rules; `[]` removes no branch of the project (ADR 0061). */
  readonly branchRetentionRules?: readonly BranchRetentionRule[];
  /** Goes back to the server's branch removal rules. */
  readonly clearBranchRetentionRules?: boolean;
}

/** Response of `PATCH /api/admin/projects/{id}`. */
export interface ProjectSettings {
  readonly id: string;
  readonly name: string;
  readonly repoUrl: string | null;
  readonly mainBranch: string;
  readonly ruleStates: RuleStates;
  readonly ruleSettings: RuleSettings;
  readonly activeBranchWindowDays?: number | null;
  readonly qualityGate?: QualityGatePolicy | null;
  readonly severityOverrides?: SeverityOverrides;
  readonly analysisExclusions?: readonly string[];
  readonly coverageExclusions?: readonly string[];
  readonly branchRetentionRules?: readonly BranchRetentionRule[] | null;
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
  /** The dependency advisories by severity (`severities` are code issues only). */
  readonly advisorySeverities?: readonly { readonly severity: Severity; readonly count: number }[];
  /** Security hotspots by severity. */
  readonly hotspotSeverities?: readonly { readonly severity: Severity; readonly count: number }[];
  /** Code smells by severity. */
  readonly codeSmellSeverities?: readonly { readonly severity: Severity; readonly count: number }[];
}
