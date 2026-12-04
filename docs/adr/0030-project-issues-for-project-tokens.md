# 0030 — Project tokens read their project's open issues

Status: accepted. Amends ADR 0015 (who reads what) and ADR 0020 (project token endpoints).

## Context

We want people and coding agents (Claude in a CI or cloud session) to fix what Lydius found without opening the dashboard. Reading findings needed a signed-in user or the admin key, and the admin key can do everything (delete projects, manage users), so it is no credential to hand to a tool. The CLI could only scan.

A Model Context Protocol (MCP) endpoint, connected once in an assistant, is where this should end up, but it needs a credential that covers every project a person can see (personal access tokens), which is a larger change. This decision is the first step and is built so the MCP endpoint can reuse it.

## Decision

- **A project token may read its own project's open issues**, and nothing else it could not already reach:
  - `GET /api/project/issues?branch=&severity=&kind=&ruleId=&path=&newOnly=&page=&pageSize=` lists the open issues of a branch (the project's main branch by default): the findings of the branch's latest analysis, less those whose issue is triaged as false positive or won't fix. New first, then most severe, then by path, rule and line; 50 per page by default, at most 200. `path` is a prefix of the file path. The response names the analysis (branch, commit, gate, dashboard link). 404, with a problem detail, while the branch has no analysis.
  - `GET /api/project/issues/{id}` returns one finding of any of the project's analyses with its snippet (as uploaded, so already masked by the CLI, ADR 0018), its dependency paths and its dashboard link. A finding of another project is a 404, not a 403, so ids do not reveal other projects.
  - The contracts (`ProjectIssuesResponse`, `ProjectIssueDetail`) live in `Lydius.Core.Contracts`, like the other CLI contracts.
- **One query for every caller**: `IssueQueryService` (`src/Lydius.Api/Issues`) answers "open issues of a project's branch" and "one issue of a project" without knowing who asks; the endpoints check the token and pass its project. The MCP endpoint will call the same service after its own authorization. The dashboard's findings list shares the filters and the order (`FindingQueries`).
- **`lydius issues`** lists them (`--branch`, `--severity`, `--kind`, `--rule`, `--path`, `--new-only`, `--limit` (50; it reads pages up to the limit), `--json`) and **`lydius issues show <id>`** prints one with its code and how a vulnerable package gets in. Both take `--server`/`--token` or `LYDIUS_SERVER_URL`/`LYDIUS_TOKEN`, like `scan`. Exit codes: `0` success, `2` error.

## Consequences

- A leaked project token now also exposes that project's findings and the masked snippets around them, not just uploads. Tokens are already per project, stored hashed, shown once and replaceable from the dashboard (ADR 0014); revoking one still cuts both.
- Coding agents can fix issues with the token CI already has: `lydius issues --json`, then `lydius issues show <id>`.
- Next: personal access tokens and an MCP endpoint (`/mcp`) over `IssueQueryService`, so an assistant connects once for every project the person can read.
