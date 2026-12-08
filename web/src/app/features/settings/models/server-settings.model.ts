import { QualityGatePolicy } from '../../../models/quality-gate.model';

/** `GET /api/admin/settings`: settings admins change in the dashboard. */
export interface ServerSettings {
  /** Whether `/mcp` answers and users may make access tokens for it (ADR 0031). */
  readonly mcpEnabled: boolean;
  /** Default number of days a branch or merge request stays in a project's default list (`0` = all). */
  readonly activeBranchWindowDays: number;
  /** Days historical analyses are kept before background cleanup (`0` = keep forever). */
  readonly analysisRetentionDays: number;
  /** Default quality gate policy for projects without an override. */
  readonly qualityGate: QualityGatePolicy;
}
