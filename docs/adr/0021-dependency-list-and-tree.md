# 0021 — Dependency list and tree

Status: accepted (dashboard split by ecosystem and tree top level changed by ADR 0023)

## Context

Every analysis already uploads its dependencies (package, version, direct or transitive, lockfile), but the dashboard never showed them. People want to see what a project depends on, and, for a vulnerable transitive package, which direct dependency pulls it in. That needs the links between packages for the whole lockfile, not only the shortest paths to vulnerable packages that findings carry (ADR 0019).

## Decision

- **Each dependency lists the packages it depends on** (`Dependency.DependsOn`, `PackageRef`s from the same lockfile), taken from the dependency graph the parsers already build for dependency paths (ADR 0019; `DependencyGraph.Link`): the children of every install of the package, local projects left out. Resolution is therefore the same as for paths (Node's lookup for npm, per target framework for NuGet).
  - The same package and version installed in several places is now reported once (direct if any install is), with the union of its links.
- **Upload:** `UploadedDependency.DependsOn` (optional, at most 1,000 per package), so older CLIs keep working. Stored as `dependencies.DependsOn`, a `text[]` of `name@version` keys; existing rows get an empty array.
- **API:** `GET /api/analyses/{id}/dependencies` returns every dependency of the analysis with the ids of its children (resolved within the lockfile, ignoring case) and the advisories affecting it, and `hasGraph` (false when no links were uploaded). Same read policy as the other dashboard reads (ADR 0015). The whole list comes in one response: lockfiles hold hundreds to a few thousand packages, and the tree needs the whole graph anyway.
- **Advisories per dependency** are read back from the SCA findings of the same analysis: the finding's lockfile and the package and versions its message starts with. The message format lives in one place, `ScaFindingMessage` (Core), used by the analyzer to build it and the API to parse it.
- **Dashboard:** a project's pages get tabs, **Analyses** (`/projects/:projectId`) and **Dependencies** (`/projects/:projectId/dependencies`), under a shared header (`project-header`: name, branch picker, settings link) styled like the settings tabs (ADR 0018). The tabs keep the selected branch. The dependencies tab shows the latest analysis of that branch (the main branch by default). All state is in the query string (ADR 0006): `branch`, `view=tree`, `q`, `lockfile`, `vulnerable=true`, `sort=severity`, `page`.
  - **Grid:** one row per package, version and lockfile; sortable by name or most severe advisory; 100 rows per page, paged in the browser. Advisory ids link to their findings.
  - **Tree:** per lockfile, direct dependencies at the top (then packages no direct one leads to, e.g. through project references), each opening onto its children. A package already on the path is shown as circular and not opened again. A dot marks packages that pull in a vulnerable one, coloured by the worst severity below. Filtering keeps only the branches that lead to a match, opened. At most 5,000 lines are drawn at once.

## Consequences

- The tree is a view of a graph: a package with several parents appears under each of them, so a filtered tree can repeat a branch many times. That is the point (it shows every way a package is pulled in), but it can be long.
- Analyses uploaded before this change, or by older CLIs, show the grid and only the top level of the tree, with a note.
- Linking advisories through the finding message couples the dashboard to that format; changing it means changing `ScaFindingMessage` only, but old analyses keep the old messages.
