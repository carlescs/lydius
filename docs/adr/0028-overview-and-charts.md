# 0028 — Overview page and charts

Status: accepted (M3). Amends ADR 0006.

## Context

The home page only said whether the server was up. Seeing how the projects are doing meant opening each one, and the numbers on the project and analysis pages were plain counts: no trend, no split by severity.

## Decision

- **The home page (`/?days=30`) is an overview of every project**, from their main branches: tiles (projects passing the gate, open issues, critical and high, scans in the range), open issues over time, open issues by severity and by kind, scans per day by quality gate, a projects table (failing first, then passing, then never analyzed, each with a thin severity bar) and the latest analyses. The range (7, 30 or 90 days) lives in the query string like other page state (ADR 0006). With no projects it says how to start, with a link to add one for admins.
- **`GET /api/overview?days=30`** (7 to 90; reader policy, ADR 0015) returns all of it in one call: each project with its latest main-branch analysis and that analysis's findings per severity, the totals per severity and per kind, a day per entry (UTC, oldest first, ending today) and the 8 latest analyses of any branch. "Open issues" on a day is the sum, over projects, of the findings of the latest main-branch analysis made by the end of that day; the latest analysis before the range gives each project its starting point. Scans per day count analyses of every branch and merge request.
- **`GET /api/branches/{id}/trend?limit=30`** (1 to 100) returns a branch's latest analyses, oldest first, with findings per severity. The project page charts it as stacked columns ("Issues over the latest analyses", once a branch has two analyses); a column opens its analysis.
- **The analysis page splits its findings by severity** in a segmented bar built from the findings facets; selecting a part filters by that severity.
- **Charts are our own SVG components** in `web/src/app/components/charts` (`column-chart`, `line-chart`, `segmented-bar`), not a chart library: three simple forms do not justify the bundle size, and our own components follow the design tokens and dark mode (ADR 0027) with no extra theming. They measure their width with a `ResizeObserver`, so text is never stretched.
- **Chart rules:** thin columns (at most 24px) with rounded tops and 2px surface gaps between stacked parts, a 2px line over a light wash, hairline grids, round axis ticks; a legend whenever there are two series or more; text in text colours, never in series colours. Every chart has a hover and keyboard tooltip (focus the chart, then the arrow keys, Home, End and Enter), an accessible name that sums it up, and a "Show as a table" view with every value.
- **Colours carry meaning only where it is real:** severities use the severity tokens (as the badges do), gate results use success and danger, and they always come with labels (legend, tooltip, table). Kinds, which have no order, are bars of one colour.

## Consequences

- The overview runs a handful of queries whatever the number of projects; the trend reads every main-branch analysis in the range, which is small (a few per day per project).
- Days are UTC, so for people far from UTC a late scan can count on the next day.
- New charts should reuse these components and their rules; anything they cannot draw (pies, maps, scatter plots) needs another decision first.
