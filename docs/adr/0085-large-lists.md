# 0085 — Large lists: advisories, rules and modules

Status: accepted. Amends ADR 0058 (list toolbar), the vulnerability feed of ADR 0065, ADR 0069 (rule states) and ADR 0071 (architecture charts).

## Context

Three pages showed everything they had. Advisories listed the more than 240,000 the server syncs, without saying which ones are in a project, not even on an advisory's own page. The Rules settings, the server's and each project's, drew close to 1,500 rules with three controls each, over a hundred screens, with the Save button at the top. The architecture tab listed every module of a repository by columns called Ca, Ce, I, A and D that nothing explained.

## Decision

- **Advisories start with the projects'.** The page shows the advisories open on a project's main branch, with a Projects column; "All advisories" (`?scope=all`) shows every synced one. An advisory's page lists the projects it is open in, with the installed versions and the file, linked to the finding. "Open" means the same as in the home page's feed: an SCA finding that is not dismissed in the latest analysis of the main branch. `OpenAdvisories` answers it for all three. A scanner may report an advisory by another id than the synced one (Trivy reports CVEs), so ids are also matched by alias.
- **The API's default stays `all`.** `GET /api/advisories` takes `scope=projects`; without it, it answers as before. Only the page has the other default.
- **Rules are closed until opened.** Plugins and their groups are headings that open, with how many rules are on and changed. A closed group draws nothing. Up to 50 rules are shown open, so a search or a filter shows its results at once. What the user opened is forgotten when the filters change, and is not in the query string.
- **The same toolbar for the server's rules and a project's**: search, plugin, type (code issues, code smells, security hotspots, advisories), status, severity and "Changed", in the query string. The buttons that set a whole group act on the rules shown, and say so ("All shown off") when a filter is set.
- **A save bar** (`components/save-bar`) ends the form. With changes to save it stays at the bottom of the screen, says how many rules changed and why they cannot be saved: the invalid setting may be in a closed group.
- **The 20 modules furthest from the main sequence** are listed, worst first, with a button for all of them (`?modules=all`). Isolated modules come last, as their distance means nothing. The metrics are explained above the table.

## Consequences

- The browser still gets every rule and every module; only drawing them is put off.
- The page's find (Ctrl+F) does not see closed groups; the search does.
- A project scanned only on other branches, or never, has no advisories on the page.
