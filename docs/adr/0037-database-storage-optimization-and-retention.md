# 0037 — PostgreSQL storage optimization, deduplication and analysis retention

Status: accepted (extends ADR 0004, ADR 0018, ADR 0019, ADR 0021 and ADR 0036)

## Context

Lydius scans run on every commit and pull/merge request. Over time, storing full dependency graphs per analysis (`dependencies` rows), repeating identical code snippets, dependency paths and complexity breakdowns per finding (`findings`), storing enum columns as `varchar(20)`, indexing unused `(ProjectId, Status)` pairs on `issues`, keeping full OSV advisory payloads for withdrawn or unchanged advisories, and retaining all historical scans indefinitely caused PostgreSQL storage to grow roughly linearly with commit volume.

## Decision

Optimize PostgreSQL storage in three steps without changing client uploads or API responses:

1. **Advisory storage, TOAST compression and index cleanup (`OptimizeAdvisoryStorageAndDropUnusedIndex`):**
   - `advisories` and `advisory_packages`: omit `advisory_packages` rows for withdrawn advisories, store only `SEMVER`/`ECOSYSTEM` `ranges` (with events) and non-empty `versions` in `AffectedJson`, and skip unchanged advisories (`Modified` and `Withdrawn` equal) during sync upserts.
   - Drop the unused `IX_issues_ProjectId_Status` index.
   - Enable `COMPRESSION lz4` on large TOASTable `text`, `jsonb` and `bytea` columns (`findings.Message`, `advisory_packages.AffectedJson`, `advisories.Summary`, `user_passkeys.AttestationObject`, `user_passkeys.ClientDataJson`, and later `content_blobs.Content` and `dependency_snapshots.DependenciesJson`).

2. **Structural deduplication and schema slimming (`SlimSchemaAndDeduplicateBlobs`):**
   - Replace per-analysis `dependencies` rows with content-addressed `dependency_snapshots` (`Id`, unique SHA-256 `Hash`, `DependenciesJson` `jsonb` with `lz4` compression), linked via nullable `analyses.DependencySnapshotId`.
   - Move `findings.Snippet`, `DependencyPaths` and `Complexity` into content-addressed `content_blobs` (`Hash` SHA-256 primary key, `Content` `text` with `lz4` compression) referenced by nullable hash foreign keys (`SnippetHash`, `DependencyPathsHash`, `ComplexityHash`) with `DeleteBehavior.Restrict` and partial indexes (`WHERE ... IS NOT NULL`).
   - Omit default documentation URLs (`RuleCatalog.DefaultHelpUri`) from `findings.HelpUri` on upload and rehydrate them when reading findings or issues.
   - Drop duplicated, unread columns from `issues` (`RuleId`, `Severity`, `FilePath`, `Message`).
   - Convert enum columns (`GateStatus`, `FindingKind`, `Severity`, `IssueStatus`, `Ecosystem`) from `varchar(20)` to `smallint`.

3. **Configurable analysis retention and orphan cleanup (`AddAnalysisRetentionSetting`):**
   - `server_settings.AnalysisRetentionDays` (default `90`, range `0..3650`, where `0` keeps forever via `RetentionLimits`), configurable in **Settings → Server** (`GET`/`PATCH /api/admin/settings`).
   - `RetentionCleanupService` in `Lydius.Data`, run periodically by `RetentionWorker` in `Lydius.Worker` (default daily, configurable via `Retention:Interval`), deletes historical analyses older than the cutoff in batches while always preserving:
     - the latest analysis of every branch,
     - baselines referenced by retained analyses, and
     - analyses referenced by `Open` issues' `LastSeenAnalysisId` (for rules turned off), and by dismissed issues' (ADR 0045).
   - After deleting expired analyses (and also when retention is `0`, e.g. after project or branch deletions), `RetentionCleanupService` sweeps unreferenced `dependency_snapshots` and `content_blobs`. Upload transactions acquire `FOR KEY SHARE` locks on reused snapshots and blobs so concurrent cleanup never removes rows referenced by an in-flight upload.

## Consequences

- Repeated commits and branches with unchanged lockfiles or findings share one `dependency_snapshots` row and `content_blobs` rows instead of duplicating them per scan.
- Existing databases migrate forward automatically on startup via EF Core migrations; downgrading `SlimSchemaAndDeduplicateBlobs` restores columns/tables for `findings` and enum types cleanly.
- Keeping every branch's latest analysis guarantees baseline diffs, project issue queries and branch dependency views keep working even after old commit history is pruned.
