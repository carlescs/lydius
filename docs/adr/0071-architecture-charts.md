# 0071 — Architecture charts: cycles, rule limits and one state for the tab

Date: 2026-12-15
Status: Accepted (builds on ADR 0068)

## Context

The architecture tab (ADR 0068) gained three D3 diagrams: a force-directed dependency graph, the main sequence and a
treemap. A review found them hard to act on:

- The graph was a "hairball" that did not show **dependency cycles**, the structural problem people most often look for.
- Each chart coloured nodes "healthy / moderate / high risk" with its own meaning (distance for modules; LCOM4 or Ce
  for types; LCOM4 or instability in the treemap) and its own fixed cut-offs (Ce 15 and 25, LCOM4 2), unrelated to the
  project's `high-coupling` and `low-cohesion` settings. The treemap and the main sequence had no legend, and red against
  green carried the meaning alone. The treemap marked high instability as bad, which it is not for leaf code.
- The diagrams had their own search beside the page's, kept no state in the query string (ADR 0006), and linked nowhere:
  a selected type did not lead to its file, its findings or its row.
- The main sequence had no labels (finding the outlier meant hovering every bubble), coloured by distance (which the
  position already shows), and put every module with no coupling at `I = 0`, in the zone of pain.

## Decision

- **Cycles on the server.** `DependencyCycles.Find` (`Lydius.Core.Analysis`) returns the strongly connected components
  with more than one member of the module edges and, separately, of the type edges, per language (Tarjan's algorithm,
  iterative). They are computed on read from the stored edges, so older analyses get them too and nothing is stored:
  `GET /api/analyses/{id}/architecture` and `/architecture/graph` return `moduleCycles` and `typeCycles` (language and
  sorted members, largest first), after the language filter and before the search.
- **The project's limits.** Both endpoints return `limits`: per language, the `max` of the project's
  `{language}/high-coupling` and `{language}/low-cohesion` rules, or the rules' defaults. The dashboard colours types by
  them whether or not the rules run, so the charts say what the rules would report.
- **One colour system** (`models/architecture-health.ts`): every chart and table shows *within*, *near* or *over* a
  limit with the `--color-chart-within/near/over` tokens (blue, amber, red: checked for colour-vision deficiencies on
  both themes with the dataviz palette validator). Types are over when `Ce > maxCoupling` or `LCOM4 > maxLcom4`, near
  when `Ce` is above three quarters of the maximum. Modules are judged by distance (near from 0.35, over from 0.6);
  modules with no coupling are never flagged. "Over" always has a second cue (an outer ring in the text colour, an
  outline in the treemap, a dot in the tables), and every chart has a legend that names the numbers. Cycle members have a
  dashed red ring and cycle edges are dashed. Instability is no longer a colour.
- **The main sequence colours by language** (`--color-chart-csharp`, `--color-chart-typescript`), labels the modules
  furthest from the line (up to 8, from distance 0.35), the selection and search matches, rings cycle members, and leaves
  out modules with no coupling (saying how many). A selected module says which zone it drifts toward and links to the
  graph.
- **One state for the tab.** The page's search and language filter the diagrams as they filter the tables. The
  diagram (`view`), the graph's level (`level`), the selected node (`node`, a module name or type key) and "only cycles"
  (`cycles=true`) are query parameters of the analysis page and the project's architecture page; changing them does not
  reload the tables. Selecting one node after another replaces the history entry.
- **The inspector leads somewhere.** A selected graph node lists what it depends on and what uses it (cycle partners
  first, each selectable), why it is near or over its limits, and its cycle; "Show in the tables" searches for it, and a
  type links to the analysis's findings in its file.

## Consequences

- No migration: cycles and limits are computed per request from data already stored. Graphs are at most a few hundred
  thousand edges (`UploadedArchitectureMetrics.MaxEdges`), which Tarjan's algorithm handles in linear time.
- The colours of a project's charts follow its rule settings: raising `max` turns types blue again.
- Left for later: a focused view of one node's neighbourhood instead of the 600-type limit, comparison with the previous
  analysis (new cycles, drift), and trends of the summary over time.
