# 0042 — Configurable global and per-project quality gate

Status: accepted (extends ADR 0005 and ADR 0018)

## Context

The quality gate had a single hardcoded rule: fail on any new critical or high issue (`Severity.High` and above, excluding dismissed issues). Teams need to tune when a scan passes or fails — both server-wide defaults (for example allowing a grace limit or failing on medium issues) and per-project overrides (for example stricter gates on production services or open-issue caps).

## Decision

- **Multi-condition policy (`QualityGatePolicy`).** A policy holds zero or more `QualityGateCondition` entries, each specifying:
  - `Scope`: `New` (introduced since the baseline) or `Open` (all non-dismissed issues in the analysis).
  - `Severity`: `Critical`, `High`, `Medium`, `Low`, or `Info`.
  - `Match`: `AtOrAbove` (that severity and higher) or `Exact` (only that severity).
  - `MaxIssues`: non-negative integer threshold (`0`–`1,000,000`); the condition fails when the non-dismissed count exceeds `MaxIssues`.
  - An empty condition list always passes. The default policy is one condition: `New`, `High`, `AtOrAbove`, `MaxIssues = 0` ("no new critical or high issues").
- **First analysis.** Analyses with no baseline have no new issues, so `New` conditions pass; `Open` conditions still evaluate against the analysis's non-dismissed issues and can fail a first scan if exceeded.
- **Global default and project override.** `ServerSettings.QualityGate` stores the server-wide default (`jsonb`, defaulting to the MVP rule). `Project.QualityGate` stores an optional per-project override (`jsonb`, nullable; `null` inherits the server default).
- **API.** `GET/PATCH /api/admin/settings` reads and updates the global policy; `PATCH /api/admin/projects/{id}` sets `qualityGate` or clears it with `clearQualityGate: true`; `GET /api/projects/{id}` returns `qualityGate`, `effectiveQualityGate`, and `defaultQualityGate`.
- **Evaluation timing.** Policy changes apply to future uploads and to dismissal/reopen recounts (`IssueCounts.RecountAsync`), leaving previously stored historical analyses untouched.
- **Dashboard.** Dedicated **Quality gate** tabs in **Settings** (`/settings/quality-gate`) and **Project settings** (`/settings/projects/{id}?tab=quality-gate`) share a reusable condition-list editor.

## Consequences

- Existing tests and deployments keep the exact default behavior ("no new critical or high issues") with zero configuration.
- Previously evaluated historical analyses remain immutable snapshots of the gate as it stood when they were scanned (unless an issue is later dismissed or reopened).
