# 0045 — Where dismissed issues are listed

Status: accepted (M6). Refines ADR 0032 and ADR 0033.

## Context

A dismissal covers its fingerprint on every branch of the project (ADR 0033). Both the analysis page and the project's issues tab listed dismissed findings the same way: the findings of one analysis whose issue is dismissed now. So every analysis that reported the code listed a dismissal, even one made later from another analysis or branch. And the issues tab, which shows the branch's latest analysis, lost a dismissed issue as soon as a scan stopped reporting it.

## Decision

- **A dismissal records its analysis.** `Issue.DismissedInAnalysisId` is the analysis whose finding was dismissed (from its finding page or over MCP). It is set on the issue of every branch, cleared on reopening, and copied when a new issue inherits a dismissal from another branch.
- **An analysis page lists the dismissals made from it.** `GET /api/analyses/{id}/findings` (scope `Analysis`, the default) lists, besides the findings that count, only the findings dismissed from that analysis. Dismissals made before this change have no analysis recorded and still show on every analysis that reports them. Findings dismissed from another analysis are hidden there, as they do not count either.
- **The issues tab lists every dismissed issue of the branch.** With `scope=Branch` the same endpoint lists every dismissed issue of the analysis's branch, at the last analysis that reported it, even if this one no longer does. Such a finding carries its `analysisId` so the dashboard links to its page, and it is never new.
- **Retention keeps them.** Retention cleanup (ADR 0037) keeps the analysis where a dismissed issue was last seen, as it does for open issues, so the issues tab can still list it.

## Consequences

- The facets' `total` and `dismissedCount` count the dismissed findings that the list shows, so they differ between the two pages. The analysis's stored `DismissedIssues` still counts every finding of that analysis that is dismissed, which is why its counts leave them out (ADR 0033).
- The analysis page's "Dismissed" figures per category (`AnalysisSummary.Breakdown`) count the same dismissals its list shows.
- A finding dismissed from another analysis does not show on this analysis's page at all, not even with "Show dismissed". Its finding page, reached from the analysis where it was dismissed or from the issues tab, still shows the dismissal.
