# 0057 — Dependency advisories apart from code issues

Status: accepted

## Context

Vulnerable packages (SCA findings, matched against OSV advisories) were counted and listed together with the findings of the analyzer rules and secrets. A project with many advisories looked as if its code were in bad shape, and one quality gate condition decided about both.

## Decision

- **Two categories, one data model.** *Advisories* are the findings of kind `Sca`; *code issues* are `Sast` and `Secret`. Findings, issues and fingerprints are unchanged.
- **Counts.** `NewIssues` and `ExistingIssues` on an analysis stay the totals. `Analysis` gains `AdvisoryNewIssues` and `AdvisoryExistingIssues` (migration `SplitAdvisoryCounts`, which fills them for stored analyses); code counts are the totals minus the advisories (`codeNewIssues`, `codeExistingIssues` in the dashboard API). They are kept up to date when issues are dismissed or reopened.
- **Dashboard API.** Severities, trends and open-issue counts of the project list, the overview and branch trends are code only; each has an advisory counterpart (`advisorySeverities`, `advisoryIssues`, `openAdvisories`). `GET /api/analyses/{id}/findings` takes `kind=` (repeatable), and its facets follow it. The upload response reports `advisoryNewIssues` and `advisoryExistingIssues`.
- **Quality gate.** A condition has a `category`: `Code`, `Advisories` or `All`. Conditions stored without one are `All`, so gates behave as before until someone changes them; new conditions in the editor start as `Code`. The default gate is unchanged (`All`: no new critical or high issues). Each category has its own conditions, and the gate's reason says what failed ("1 new critical or high dependency advisory(ies)").
- **Dashboard.** The analysis page has an Advisories tab next to Findings, the project's issues tab switches between code issues and advisories (`?category=advisories`), and the home page has its own tile. Existing counters (new, existing, open) mean code issues. Fixed issues still count both kinds.
- **Not changed:** the CLI and MCP (`kind` filters already exist there), the PR summary and its totals.

## Consequences

- Reports to code hosts still show the total number of new issues; only the dashboard separates them.
- Anything reading `newIssues` from the dashboard API for "code issues" must switch to `codeNewIssues`.
