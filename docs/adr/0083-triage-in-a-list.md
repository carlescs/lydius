# 0083 — Going through a list of issues

Status: accepted. Amends ADR 0032 (dismissing), ADR 0058 (lists) and ADR 0070 (blocking issues).

## Context

Triage means going through a list: open an issue, decide, take the next one. The dashboard got in the way of it. Going back to a list closed its groups and started at the top. Dismissing an issue took it out of the list, and with it the links to the previous and next one. Those links were worked out from the page of the list the issue was on, which is not known in a grouped list, so they were missing there. Each issue had to be dismissed on its own page. And on a failed analysis the tab said "Findings 38" while its list showed "9 of 59", because the blocking issues can be of every kind but had no place of their own.

## Decision

- **Blocking issues have a tab**, `?tab=blocking`, shown first while an analysis fails its gate on issues, and where it opens unless the link sets a tab or filter or says `blocking=false`. It lists issues of every kind; the other tabs always list all of theirs. In the API, the facets of a `blocking=true` list count that list only. `?blocking=true` still opens the tab.
- **The server says what is next.** `GET /api/analyses/{id}/findings/{findingId}/neighbours` takes the list's filter, sort and grouping, and answers with the finding's place and the findings around it, in the order the list shows them, group by group. It reads the ids of the whole list, not its findings. Links to findings no longer carry a page.
- **A dismissed finding keeps its place.** The page remembers where the finding was, so the previous and next links stay, and "Next finding" takes the focus where the Dismiss button was.
- **Lists remember where the user was**: which groups were open, how much of them was loaded and which finding was opened, in memory (`ListPlaceService`). It is restored only on Back and on the finding page's link to its list; any other way in starts at the top. It is not in the query string, as it is not something to share, and a group's key can be a long path.
- **Findings opened from a project's issues go back there** (`from=issues`), not to the analysis that found them.
- **Several findings are dismissed at once** with `PUT /api/analyses/{id}/findings/dismissals`: up to 500 of one analysis, all or none, for one reason. Counts and gates are worked out once. Findings are ticked in the list; a group's or repeat's checkbox ticks those loaded, never ones the user has not been shown. Reopening stays one at a time.

## Consequences

- Dismissing in bulk is as open as dismissing one: any signed-in user. MCP still dismisses one at a time.
- A changed filter clears the ticks. Reloading the page forgets the place in the list.
