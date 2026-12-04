# 0023 — NuGet dependencies from project.assets.json, and dependencies split by ecosystem

Status: accepted

## Context

SCA read NuGet dependencies only from `packages.lock.json`, which a project writes only when it opts in (`RestorePackagesWithLockFile`). Most .NET repositories, Lydius included, have none, so their NuGet packages never reached the dependency list, and their advisories were never checked. On the dashboard, npm and NuGet packages were mixed in one list, and the tree put packages that no direct dependency leads to at its top level next to the direct ones, so the top level did not mean "direct" any more.

## Decision

- **A .NET project (`*.csproj`, `*.fsproj`, `*.vbproj`) without a `packages.lock.json` next to it is read from `obj/project.assets.json`**, the file `dotnet restore` writes (`NuGetAssetsFileParser`). Packages are the `"package"` entries of every target (framework, or framework and runtime), merged; a package is direct when the project references it (`project.frameworks.*.dependencies`, target `Package`). The graph is built per framework like the lockfile's, with project references as roots. A lockfile, when there is one, still wins.
  - The manifest path is the project file's (`src/Api/Api.csproj`), not the assets file's: it is committed, stable, and what people recognise. SCA fingerprints use it like a lockfile path.
  - `obj/` is skipped by workspace enumeration and ignored by git, so the assets file is looked up next to each project file found, not enumerated.
  - The scan has to run after a restore (or a build). Without one, the project contributes no dependencies, as before. CI already restores before `lydius scan`.
- **Dashboard: dependencies are split by ecosystem.** The dependencies tab shows one chip per ecosystem found (All, npm, NuGet, with counts), kept in the query string as `ecosystem=`; picking one narrows the counts, the manifest filter, the grid and the tree. With all ecosystems shown, the grid groups rows under a heading per ecosystem (npm first, then NuGet), and the tree groups lockfiles under an ecosystem heading.
- **The tree's top level holds only direct dependencies**; transitive packages appear only under the packages that depend on them. Transitive packages no direct dependency leads to (through project references, or every transitive one when an older CLI uploaded no links) sit under one "Other transitive packages" line at the end of their lockfile, closed by default.

## Consequences

- Repositories without lockfiles now get NuGet dependencies and NuGet advisories once they scan with this CLI after a restore. Their first such analysis reports those advisories as new issues.
- A project that later adds a `packages.lock.json` changes its manifest path, so its SCA issues are seen as fixed and new once.
- The assets file reflects the last restore on the build machine (configuration, runtime identifiers), which is what the build used, unlike a lockfile, which is committed.
