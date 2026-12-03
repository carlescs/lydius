# 0019 — Dependency paths for vulnerable packages

Status: accepted

## Context

An SCA finding said which package and versions an advisory affects, but not how the package gets into the project. For a transitive dependency, the fix is usually to upgrade the direct dependency that pulls it in, so people need the path from what they reference to the vulnerable package.

## Decision

- **The lockfile parsers also build a dependency graph** (`DependencyGraph`, returned by `Read` next to the dependencies; `Parse` still returns only the dependencies). Nodes are installs, roots are what the project references directly:
  - npm v2/v3: every install in `packages`, with dependencies resolved the way Node does (the nearest `node_modules/<name>` at or above the dependent, following `link` entries). The root's declared dependencies are roots, and so are workspace members (local code).
  - npm v1: every entry of the nested tree; `requires` resolves in the entry's own `dependencies`, then in enclosing levels. Roots are top-level entries named in `package.json`.
  - NuGet: one graph per target framework (runtime-specific sections join their framework's). `Direct` packages and `Project` references are roots; a project has no version.
  - With no roots at all (an npm v1 lockfile without `package.json`), paths start at packages nothing depends on.
- **Paths:** for each finding, the shortest path from each root that reaches one of the vulnerable installs, shortest first, without repeats, at most 10 (`PackageRef.MaxPathsPerFinding`) of at most 100 packages. A path runs from the direct dependency (or project) to the vulnerable package; a direct dependency's path is just itself. All paths would be exponential, and the shortest per direct dependency answers "what do I upgrade".
- **Contract:** `Finding.DependencyPaths` and the optional `UploadedFinding.DependencyPaths` (lists of `{ name, version }`). Older CLIs send none. The server validates the limits and stores the paths as `jsonb` in `findings.DependencyPaths`; `GET /api/analyses/{id}/findings/{findingId}` returns `dependencyPaths` (empty when there are none).
- **Display:** the CLI log prints up to three paths under each finding (`via: a@1.0.0 > b@2.0.0`) and counts the rest; the dashboard's finding page shows all of them for SCA findings, in place of the code (they have no line).
- Paths are not part of the fingerprint: a dependency that gets in another way is still the same issue.

## Consequences

- Package names and versions of the project's dependency tree (along the paths) reach the server; the dependency list already did.
- Paths are per analysis, like the rest of a finding, so they show how the package got in at that scan.
- The pull request comment and check run annotations do not show paths yet.
