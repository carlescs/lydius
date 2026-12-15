import { BranchRetentionRule } from '../../../models/branch-retention.model';
import { QualityGatePolicy } from '../../../models/quality-gate.model';
import { RuleStates, SeverityOverrides } from '../../rules/models/rule.model';

/** `GET /api/admin/settings`: settings admins change in the dashboard. */
export interface ServerSettings {
  /** Whether `/mcp` answers and users may make access tokens for it (ADR 0031). */
  readonly mcpEnabled: boolean;
  /** Whether people may sign in with passkeys and add new ones (ADR 0054). On by default. */
  readonly passkeysEnabled: boolean;
  /** Default number of days a branch or merge request stays in a project's default list (`0` = all). */
  readonly activeBranchWindowDays: number;
  /** Days historical analyses are kept before background cleanup (`0` = keep forever). */
  readonly analysisRetentionDays: number;
  /**
   * Rules that remove branches with no analysis for some days, by name pattern; the first match
   * applies and main branches are never removed (ADR 0061). Projects may override them.
   */
  readonly branchRetentionRules: readonly BranchRetentionRule[];
  /** Default quality gate policy for projects without an override. */
  readonly qualityGate: QualityGatePolicy;
  /**
   * Severities every project gives rules in place of their own (rule id → severity), unless a project overrides
   * them too (ADR 0048). Sending it replaces the map: a rule left out goes back to its own severity.
   */
  readonly severityOverrides: SeverityOverrides;
  /**
   * Rules turned on or off for every project (rule id → state), unless a project chooses too (ADR 0069).
   * Sending it replaces the map: a rule left out goes back to its plugin's default. Missing from older servers.
   */
  readonly ruleStates?: RuleStates;
}
