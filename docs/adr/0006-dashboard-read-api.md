# 0006 — Dashboard read API

Status: accepted (M3)

## Context

M3 adds the dashboard: a projects list, each branch's analysis history and an analysis's findings with filters. Analyses can hold up to 50,000 findings (ADR 0005), so the browser cannot load them all.

## Decision

- Read models live in the API (`Lydius.Api.Dashboard`), not in `Lydius.Core.Contracts`: only the dashboard uses them, the CLI never does.
- Endpoints, all `GET` and open like other reads (ADR 0005; since ADR 0015 they need sign-in or the admin key):
  - `/api/projects`: every project with its branch count and the latest analysis of its main branch.
  - `/api/projects/{id}`: the project and its branches, main first, then most recently analyzed, each with its latest analysis.
  - `/api/branches/{id}/analyses?page&pageSize`: history, newest first.
  - `/api/analyses/{id}`: one analysis with its project and the baseline it was compared with.
  - `/api/analyses/{id}/findings?severity&ruleId&newOnly&page&pageSize`: filtered findings.
  - Later: `/api/overview` and `/api/branches/{id}/trend` for the home page and charts (ADR 0028).
- Lists that can grow are paged on the server: `{ items, total, page, pageSize }`, pages from 1, page size 50 by default and 200 at most.
- Findings are sorted on the server: new first, then most severe, then by path and rule. Severity is stored as text, so the query ranks it explicitly.
- The findings response also carries **facets**: counts per severity and per rule, the number of new findings and the total, computed over all of the analysis's findings, whatever the filter. The filter controls are built from them, so they only offer values that exist, and their counts don't change as filters are applied.
- `severity` may be repeated in the API (`?severity=High&severity=Critical`); the UI uses one value for now. An unknown severity is a 400.
- In the UI the filter, the page and the selected branch live in the query string, so a filtered view can be linked, reloaded and navigated with the browser's back button. Pages read them as component inputs (`withComponentInputBinding`).
- Spec helpers shared by several features go in `web/src/app/testing/` (not shipped: only specs import them).

## Consequences

- The findings endpoint runs four queries per call (page, filtered count, facets, new count). Fine at these sizes; revisit with an index on `findings ("AnalysisId", "Severity")` if it gets slow.
- Triage needs a write endpoint and authentication for people; it is left for a later milestone (open question in the plan).
