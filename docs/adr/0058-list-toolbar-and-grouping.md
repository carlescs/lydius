# 0058 — One list toolbar, and grouping findings

Status: accepted

## Context

Every list had its own controls: findings had four native selects and no search, merge requests had no toolbar, users had none, and active filters, result counts and sorting were missing or different from list to list. Long finding lists repeat the same rule over and over.

## Decision

- **One `app-list-toolbar`** (`web/src/app/components/list-toolbar`): text search (debounced), filter controls projected into it, optional sort and group-by selects, a result summary announced to screen readers, and a removable chip for each filter that is set with a "Clear all". On a phone the filters fold behind one "Filters" button with a count badge while search stays visible. All state lives in the query string (ADR 0006). Filter options without results are left out; "New only" is disabled when nothing is new.
- **Findings** (analysis page and project issues tab): `GET /api/analyses/{id}/findings` takes `q` (case-insensitive text in message, path or rule id) and `sort` (`location` or `rule`; the default is new, then severity). The table headers sort the same way (`?order=location|rule` in the dashboard URL).
- **Group by**, one level only: None, Rule group, Rule, File, Severity (`?groupBy=`). Filters narrow, grouping only arranges. Without `groupBy` the page chooses: flat up to 15 findings, rule groups above. A group header is a button (`aria-expanded`) with the name, count, worst severity and the number of new findings; groups start collapsed from six groups on, and "Expand all / Collapse all" sit above the table. The Fixed tab and the dismissed-only view stay flat.
- **Rule group** comes from the rule registry (ADR 0051): every finding carries `ruleGroup`, and the rule facets carry `group` (the Rule filter shows them as sections). Dependency advisories fall back to "Dependencies", secrets to "Secrets", and rules without a group or no longer installed to "Other", listed last.
- **Paging**: a grouped list loads 200 findings per page instead of 50 and groups the page it has, so a group can continue on the next page and its count is the count on this page. Grouping across pages on the server was left out for now.
- Also on this toolbar: merge requests (search, gate, sort) and users (search, role); both show it only when the list is long enough to need it (more than five rows).

## Also on the toolbar

The projects page (search, gate and severity filters, sort; the gate chips became a select) and the rules settings page (search over name, id, description and group; severity; "severity changed" only) use it as well. The rules toolbar shows from ten rules on.

## Not done yet

The dependencies page keeps its own toolbar: its search steps through matches and shares the row with graph controls (zoom, labels, fullscreen), which the shared toolbar does not model. Grouping across pages on the server, and sticky group headers on phones (the tables scroll inside their own container), are left out.
