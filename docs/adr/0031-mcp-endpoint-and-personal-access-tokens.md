# 0031 — MCP endpoint and personal access tokens

Status: accepted. Builds on ADR 0030; amends ADR 0015 (credentials) and ADR 0012 (authentication schemes). Amended by ADR 0032 (tools that dismiss issues).

## Context

ADR 0030 let a project token read its own project's issues, for `lydius issues` and coding agents in CI. Assistants such as Claude speak the Model Context Protocol (MCP): connected once, they can list projects, read issues and the code around them, and fix them in the repository they work in. That needs a credential that belongs to a person and covers every project they can read, not one per project, and a way for admins to decide whether the server offers this at all.

## Decision

- **An MCP endpoint at `/mcp`** (Streamable HTTP, the `ModelContextProtocol.AspNetCore` SDK), **stateless**, so any API replica answers any request and nothing is kept between calls. Three read-only tools over `IssueQueryService` (ADR 0030):
  - `list_projects`: every project with its main branch's gate, last analysis and number of open issues.
  - `list_issues(project, branch?, severity?, kind?, ruleId?, path?, newOnly?, page?, pageSize?)`: a branch's open issues, as `GET /api/project/issues` returns them. `project` is a name (exact, then ignoring case) or an id.
  - `get_issue(project, id)`: one issue with its masked snippet, dependency paths and dashboard link.
  Unknown projects and branches without an analysis are tool errors with a message the assistant can act on.
- **Off by default, switched by admins** in the dashboard (**Settings → Server**, `GET`/`PATCH /api/admin/settings`). The setting is stored in `server_settings` (one row; no row means the defaults), so it changes without a restart and every replica sees it. While it is off, `/mcp` answers 404 before authentication runs, and no new tokens can be made; existing tokens are kept (they work again when it is turned back on) and can still be revoked.
- **Personal access tokens** (`lydp_` + 256 random bits), made by each user on their **account page** (`GET`/`POST /api/auth/tokens`, `DELETE /api/auth/tokens/{id}`, signed-in session only):
  - shown once, stored as a SHA-256 hash with the last four characters as a hint;
  - a name, and an expiry of 30, 90 or 365 days or none (the API takes 1 to 365 days);
  - at most 20 per user; deleted with the user; last use recorded at most once an hour.
  - They authenticate **only** `/mcp` (their own scheme and policy): not the dashboard's endpoints, not admin endpoints, not uploads. A token reads what its user can read, which today is every project (ADR 0015).
- The account page shows the new token with the command that adds Lydius to Claude Code (`claude mcp add --transport http lydius <url>/mcp --header "Authorization: Bearer <token>"`) and the endpoint for other clients.

## Consequences

- An assistant connected with a token can read every project's findings and the masked snippets around them. Admins choose whether the server allows that at all; users choose expiry and revoke tokens themselves.
- Clients that send a bearer header (Claude Code, the MCP Inspector, most IDE agents) connect today. Connectors that sign in with OAuth (for example claude.ai's custom connectors) need an OAuth authorization server in front of `/mcp`, which is not built yet; the token model above is what it would issue.
- Tools are read-only. Triage (marking false positives) or starting scans over MCP would be new decisions. (ADR 0032 adds `dismiss_issue` and `reopen_issue`.)
