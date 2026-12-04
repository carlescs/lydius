/** `GET /api/admin/settings`: settings admins change in the dashboard. */
export interface ServerSettings {
  /** Whether `/mcp` answers and users may make access tokens for it (ADR 0031). */
  readonly mcpEnabled: boolean;
}
