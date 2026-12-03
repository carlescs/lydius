# 0005 — Uploads, issue diff and the quality gate

- Status: accepted
- Date: 2026-12-02

## Authentication

- **Admin key** — one server-wide bearer key from configuration (`Lydius:AdminApiKey`). It protects `/api/admin/*`: creating projects and rotating their tokens. With no key configured, admin endpoints reject every request.
- **Project tokens** — each project has one CI token (`lyd_` + 256 random bits, base64url). It is returned once, at creation or rotation; the server stores only its SHA-256 hash. It authorizes `POST /api/analyses` and `POST /api/advisories/query` for that project only. A plain hash is enough because tokens are random, not passwords.
- ~~Read endpoints for the dashboard stay open until users/SSO exist (open question in the plan).~~ They need sign-in since ADR 0015.

Projects are created explicitly by an admin; an upload never creates a project. Branches are created on first upload.

## Baseline

Each analysis is compared with a **baseline** analysis:

1. the branch's previous analysis; otherwise
2. for a branch other than the project's main branch, the latest analysis of the main branch (so a pull request only answers for what it introduces); otherwise
3. none: the project's first analysis. Everything found becomes the baseline and the gate passes.

New = fingerprint not in the baseline. Existing = in both. Fixed = in the baseline, not in this analysis. Counts are per distinct fingerprint; several findings with the same fingerprint are one issue.

## Issues

Issues are tracked **per branch** by fingerprint: opened when first seen, marked Fixed when an analysis no longer reports them, reopened if they come back. FalsePositive and WontFix (set by triage, in a later milestone; M3 is read-only) are kept as they are and never fail the gate.

Uploads to the same branch are serialized with a PostgreSQL advisory lock, and branches are created with `INSERT … ON CONFLICT DO NOTHING`, so concurrent CI jobs do not race.

## Gate

The server evaluates the MVP gate, **no new critical or high issues**, and returns it with the analysis. The CLI prints which findings are new and exits `1` when the gate fails. M1's local `--fail-on` flag is removed: the server's gate is the only one.

The CLI now requires a server and a token (exit `2` without them). Branch and commit come from options, `LYDIUS_*` variables, CI variables (GitHub Actions, GitLab, Azure Pipelines) or git.

## Upload format

The upload is Lydius JSON (`AnalysisUploadRequest`). Each finding carries exactly what a SARIF result needs (rule id, level, message, location, partial fingerprint), so SARIF export and import can be added without changing storage.

## Consequences

- Legacy problems never block a build; anything new at high or above does.
- A project's first analysis can never fail. Teams see the existing problems in the scan output and, later, the dashboard.
- On GitHub pull requests, `GITHUB_SHA` is the merge commit; M6 (check runs) will need the PR head SHA.
