# 0070 — Blocking issues: the analysis page leads with what failed the gate

Date: 2026-12-15
Status: Accepted (builds on ADR 0057 and ADR 0058)

## Context

The quality gate is the verdict on an analysis, but the analysis page made it a small pill beside equal-weight counts,
and its reason ("14 new critical or high issues") was text: nothing listed those 14 issues. The findings filter took
one severity, so a user could not even rebuild the list by hand, and a failed analysis opened on every finding (often
hundreds, many in vendored code). A developer arriving from a failed pull request needs the issues that fail the gate
first.

The gate can be changed after an analysis, and conditions are per project (scope, severity match, category), so the
dashboard cannot work the list out from the current gate.

## Decision

- **The analysis keeps the conditions it failed.** `QualityGate.Evaluate` returns, beside the status and reason, a
  `GateFailure` per failed issue condition: scope, the severities it counted (its `AtOrAbove` match resolved), category,
  count and maximum. They are stored in `analyses.GateFailures` (`jsonb`, `[]` when the gate passed, and for analyses
  from before this change), set on upload and again whenever the counts are re-evaluated (dismissals), and returned as
  `gateFailures` on the analysis summary. Coverage conditions are not kept: they have no issues to list.
- **`blocking=true` on `GET /api/analyses/{id}/findings`** lists the analysis's findings that its failed conditions
  counted: the union over the conditions of (severity in the counted ones, new on this analysis when the scope is
  `New`, of the condition's category). Dismissed findings never count. It combines with the other filters (`kind`,
  search, grouping...).
- **The dashboard leads with them.** `app-gate-verdict` shows the gate as the page's headline on the analysis page and
  on the project page, with "Show the N blocking issues" (the number only when one condition failed, as conditions can
  count the same issue). A failed analysis with kept conditions opens on its blocking issues, on the advisories tab
  when only advisory conditions failed, unless the query string sets another filter. `?blocking=false` turns that off
  and sticks (removing the "Failing the gate" chip, "Clear all"); `?blocking=true` turns it on with other filters.
  Finding pages carry the parameter on, so their previous/next and back links follow the same list.
- **Gate reasons use real plurals** ("1 new critical or high issue", "2 … issues"), no longer "issue(s)". Reasons
  stored before keep their text.

## Consequences

- Analyses uploaded before this change have no kept conditions: they show the verdict without the link and open on
  every finding, as before. A new scan, or a dismissal on the branch, fills them in.
- The kept conditions describe the gate as it was; changing the gate later does not change an analysis's blocking
  issues, as it does not change its status.
- The findings list is the same endpoint and component with one more filter; MCP and the CLI are unchanged.

## Amendment (2026-12-22): figures and the lists behind them

A count that links somewhere opens a list of what it counted:

- Links of counts (panels, tabs, the overview's project table) pass `blocking=false`, so a failed analysis does not
  narrow them to its blocking issues.
- A blocking list whose failed conditions count `All` categories, or different ones, is not narrowed by the tab's
  category: it lists every issue the gate counted.
- "Existing" passes `existingOnly=true`; "Fixed" passes `category=`, which narrows the fixed list; "Dismissed" counts
  the dismissals the analysis page lists (ADR 0045).

