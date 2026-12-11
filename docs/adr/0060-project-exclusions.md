# 0060: Analysis and coverage exclusions per project

Status: accepted (extends ADR 0020 and ADR 0051)

## Context

The only way to leave paths out of a scan was `lydius scan --exclude`, written into each CI pipeline. Teams want to set it once, on the server, like the rules a project turns off (ADR 0020), and they need two different things: paths that should not be analyzed at all (vendored code, samples, test fixtures, generated clients) and paths that are analyzed but should not count for code coverage (tests, migrations, generated code), as SonarQube's `sonar.exclusions` and `sonar.coverage.exclusions`.

## Decision

- **Projects store two lists of globs**, `AnalysisExclusions` and `CoverageExclusions` (`text[]`, empty by default), relative to the repository root.
- **One matcher, `PathExclusions` (`Lydius.Core.Analysis`)**, used by the CLI and the server so they agree on a pattern: `Microsoft.Extensions.FileSystemGlobbing` globs, ignoring case; a pattern without a slash matches in any folder (`*.Designer.cs`), one ending in `/` matches everything under the folder (`samples/`); backslashes, a leading `./` or `/`, blanks and `#` comments are normalized away. `--exclude` and the workspace walk use it too, so `--exclude '*.min.js'` now also matches in subfolders (patterns with a slash behave as before). At most 200 patterns of 500 characters, none with a `..` segment.
- **Endpoints**: `PATCH /api/admin/projects/{id}` takes `analysisExclusions` and `coverageExclusions` (each replaces its list; `[]` clears it); `GET /api/projects/{id}` returns them; `GET /api/project/rules` sends them to the CLI with the rules (a server without them sends none, and nothing is excluded).
- **The CLI** adds the analysis exclusions to `--exclude`, so every analyzer skips those files (SCA skips their lockfiles too), and says which patterns the project set. Files left out of the analysis have no coverage either. The coverage exclusions drop files from the coverage read from the reports before upload. The search for well-known coverage reports still skips only `--exclude`, not the project's exclusions: reports often sit under `tests/`, which projects commonly exclude from analysis.
- **The server enforces them too** (older CLIs send everything): an upload's findings in excluded paths are dropped, and its coverage of files matching either list is left out (no file left: no coverage). As with rules turned off, the baseline's findings in excluded paths are not "fixed", their open issues stay open and untouched, and the analysis's fixed list leaves them out; taking a path back in does not report its findings as new.
- **Dashboard**: a project's settings get an **Exclusions** section (`/settings/projects/:projectId/exclusions`), with one textarea per list, one pattern per line.

## Consequences

- Exclusions apply from the next scan; stored analyses keep their findings and coverage.
- Issues do not store their path, so whether an open issue is excluded is read from the finding it was last seen as (as for its rule).
- Server-wide default exclusions, and exclusions per rule (only some rules on some paths), are not modelled; they could extend the same lists later.
