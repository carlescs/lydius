# 0060 — Branch removal rules by name pattern

Status: accepted (extends ADR 0037)

## Context

Every branch that CI scans stays in the database forever, with its analyses and issues. ADR 0037 prunes old analyses but always keeps each branch's latest one, and the active branch window only hides branches from the default list. Short-lived branches (agent branches such as `claude/*`, `feature/*`) pile up, while long-lived ones (`qa`, `master`) should stay much longer. One number of days for every branch cannot express that.

## Decision

- **Rules.** A branch retention rule is a branch name pattern and a number of days: `BranchRetentionRule(Pattern, Days)` in `Lydius.Core.Contracts`. In a pattern `*` matches any run of characters (`/` included) and `?` one character; the rest matches literally and case-sensitively. Rules are an ordered list and **the first matching rule applies**; `0` days keeps matching branches, so a rule like `release/*` → `0` placed first exempts them from a broader rule below it. A branch no rule matches is kept. At most 50 rules, patterns of 1–255 characters, unique; days `0..3650` (`BranchRetention.Validate`).
- **Where they live.** Server-wide in `server_settings.BranchRetentionRules` (`jsonb`, default `[]`, so nothing is removed until an admin adds rules), edited in Settings → Server → Branch cleanup (`branchRetentionRules` in `GET`/`PATCH /api/admin/settings`). A project may override them: `projects.BranchRetentionRules` (`jsonb`, `null` inherits; `[]` removes nothing in that project), set with `branchRetentionRules` / `clearBranchRetentionRules` on `PATCH /api/admin/projects/{id}` and edited on the project's settings page. `GET /api/projects/{id}` returns `branchRetentionRules` and `defaultBranchRetentionRules`. Migration `AddBranchRetentionRules`.
- **Inactivity.** A branch's age is the time since its latest analysis (since its creation when it has none). Merge request scans count, as they are analyses of the source branch.
- **Removal.** `RetentionCleanupService` (run by `RetentionWorker`, ADR 0037) first deletes every branch whose first matching rule has days and whose latest analysis is older than that, then prunes analyses and sweeps unreferenced snapshots and blobs as before. A project's main branch (`IsMain`, or named as `Project.MainBranch`) is never removed, whatever the rules say. The delete re-checks the cutoff, so a branch analyzed between the read and the delete stays. Analyses, findings, fix snippets and issues go with the branch through the cascading foreign keys; analyses on other branches that used a removed analysis as their baseline keep working (`BaselineAnalysisId` is set to null).
- **Coming back.** A removed branch is created again by its next scan, compared with the main branch like any new branch.

## Consequences

- Admins can express "agent branches after 7 days, feature branches after 14, `qa` after 90" without touching the analysis retention.
- Dismissals on a removed branch are lost with it; dismissals on the main branch, which is never removed, are what new branches inherit anyway.
- The dashboard has no live update for removals made by the worker (the worker has no SignalR hub); pages show the change on their next load.
