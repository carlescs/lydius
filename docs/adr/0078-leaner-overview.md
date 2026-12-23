# 0078 — A leaner overview

Status: accepted. Amends ADR 0028 (overview page) and ADR 0042. The order below is now the default layout, which users can change (ADR 0080).

## Context

The overview had grown panel by panel until it said the same things several times: the "Quality gates" cards and the "Issues and advisories by project" panel both listed every project with its gate and open counts; two severity breakdowns repeated the totals of the tiles; the scans tile summed up the scans chart. "By kind" repeated the advisories and counted code smells and security hotspots as code, so it did not match the open code issues. Meanwhile code smells and hotspots (ADR 0077) had no totals, and coverage (ADR 0051) was missing.

## Decision

- **Each figure shows once.** Top to bottom: tiles, projects, trends, then recent analyses next to the vulnerability feed.
- **Tiles**: projects passing the gate, then code issues, code smells, security hotspots and vulnerabilities, each with its total, a severity bar, the critical and high count, and what is new.
- **One projects table** replaces the cards and the panel: gate and reason, the four open counts with what is new, and line coverage (overall and of new code). Failing projects come first; the column headers sort by a count (highest first) or by coverage (lowest first, projects without it last). Eight projects per page. The project picker (ADR 0042) applies to this table.
- **"Open over time" switches** between the four kinds. The scans total and pass rate move to the scans chart's heading.
- **Removed**: "By kind", the separate severity breakdowns, the active branches tile (the Projects page shows them per project).
- The API does not change: `GET /api/overview` already returned all of this. It keeps `kinds`, which the page no longer reads.

## Consequences

- The overview no longer links a severity to the projects that have it; the Projects page keeps its severity filter (`?severity=`).
- The count of fixed issues and the totals of active branches and merge requests are no longer on the overview.
- On small screens the column headers are hidden, so the projects stay in the default order.
- The page makes one request less (`/api/projects`).
