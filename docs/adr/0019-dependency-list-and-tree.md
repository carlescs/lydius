# 0019 — Dependency list and tree

Status: accepted

## Context

Every analysis already uploads its dependencies (package, version, direct or transitive, lockfile), but the dashboard never showed them. People want to see what a project depends on, and, for a vulnerable transitive package, which direct dependency pulls it in. That needs the links between packages, which the lockfile parsers did not keep.

## Decision

- **The parsers record each package's own dependencies** (`Dependency.DependsOn`, a list of `PackageRef(name, version)` from the same lockfile):
  - npm v2/v3: each package's `dependencies`, `optionalDependencies` and `peerDependencies`, resolved the way Node does (the package's own `node_modules`, then each enclosing one, up to the top level). npm v1: `requires`, resolved in the entry's nested `dependencies`, then each enclosing level. Links to local code and packages that are not installed are left out.
  - NuGet: each package's `dependencies`, resolved to the version the same target installs; merged across targets.
  - The same package and version installed in several folders is now reported once (direct if any copy is), with the union of its links.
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
