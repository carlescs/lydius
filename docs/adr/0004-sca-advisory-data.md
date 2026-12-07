# 0004 — SCA advisory data and matching

- Status: accepted
- Date: 2026-12-02

## Context

M1 needs vulnerability data for NuGet and npm, version matching, and a way for the CLI to use it. The plan left open whether the CLI asks the API or downloads an offline snapshot.

## Decisions

**Source.** The worker syncs from OSV's public data bucket (`osv-vulnerabilities.storage.googleapis.com`). The first sync of an ecosystem loads `{ecosystem}/all.zip`. Later syncs read `{ecosystem}/modified_id.csv` (newest first, read until the stored cursor) and download only the changed `{id}.json` files. When more than `FullSyncThreshold` (2000) changed, it reloads the archive instead. Progress is stored per ecosystem in `advisory_sync_states` only after all of a sync's writes succeed.

**Storage.** One `advisories` row per OSV id and, for active (non-withdrawn) advisories, one `advisory_packages` row per OSV `affected` entry of a supported ecosystem, storing only the SEMVER/ECOSYSTEM `ranges` and `versions` needed for evaluation as `jsonb` (omitting `package`, GIT ranges, and empty lists). Ranges are not turned into SQL: the API narrows candidates by (ecosystem, normalized name) and evaluates versions in code. Withdrawn advisories keep their `advisories` row without `advisory_packages` rows so they never match, and unchanged advisories (`Modified` and `Withdrawn` equal) are skipped during sync upserts. Malicious-package entries (`MAL-*`) are included.

**Lookup.** The CLI sends its package list to `POST /api/advisories/query` (at most 2000 per request; the CLI batches). Source code never leaves the build; only package names and versions do. `IAdvisorySource` keeps the door open for an offline snapshot later.

**Matching.** OSV's range algorithm (sort events; `introduced` opens, `fixed` closes at, `last_affected` closes after), plus exact `versions` lists. GIT ranges are ignored. npm uses strict SemVer 2.0; NuGet uses NuGet versioning (`NuGet.Versioning`). Package names are compared lowercased.

**Severity.** In order: the source database's rating (`database_specific.severity`, e.g. GitHub's), `Critical` for `MAL-*`, the CVSS v3 base score with standard bands, otherwise `Medium`. CVSS v4 vectors are not scored yet; in practice GitHub advisories carry their own rating.

**Findings.** One finding per (lockfile, package, advisory); several installed versions of a package in one lockfile are reported together. Fingerprint = advisory id + lockfile path + `ecosystem:package`. The version is left out so that upgrading to another still-vulnerable version is the same issue rather than "fixed + new".

**Gate (M1 only, superseded by ADR 0005).** The CLI fails (exit 1) on any finding at `--fail-on` (default High) or above. M2 replaces this with the server-side gate on *new* issues. Without `--server`, the CLI cannot check dependencies; it warns and passes. Argument errors and server errors exit 2, so they are never mistaken for a failed gate.

## Consequences

- One OSV-compatible pipeline; adding ecosystems (PyPI, Maven, ...) means a lockfile parser, a version scheme and an enum value.
- The first npm sync downloads a large archive; later syncs are small.
- Matching in code keeps the database simple and the logic unit-testable, at the cost of loading candidate rows per query (bounded by package names).
