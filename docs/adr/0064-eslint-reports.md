# 0064 — ESLint reports

Status: accepted (extends ADR 0051 and ADR 0058)

## Context

Most TypeScript and JavaScript projects already lint with ESLint, configured with their own rules and plugins
(typescript-eslint, React, Angular, security plugins). Lydius's own tree-sitter rules (ADR 0043) cover security
issues, not the hundreds of correctness and style rules ESLint has, and re-implementing them would never match a
project's configuration. Teams want those results tracked like the rest: new versus existing, on the dashboard, in the
merge request comments.

## Decision

- **Read reports, don't run ESLint.** The build runs ESLint with its own Node, configuration and plugins and writes a
  report: `eslint . --format json --output-file eslint-report.json` (or `--format json-with-metadata`, which adds each
  rule's documentation link). Running ESLint from the CLI would need Node, the project's installed dependencies and
  its configuration resolution, which the build already has.
- **Finding reports.** Like coverage (ADR 0051): `lydius scan --eslint <path-or-glob>` (repeatable), or, without it, the
  files named `eslint-report.json` or `eslint-results.json` anywhere in the repository except `.git`, `node_modules`
  and `--exclude`d paths. `--no-eslint` turns this off. The shared parts moved to `Lydius.Core.Analysis`:
  `ReportFiles` (globs and well-known names) and `ReportPathResolver` (matching report paths to repository files,
  including paths written on another machine).
- **Mapping.** A new library, `src/Lydius.Analyzers.ESLint`, turns each message into a code issue (`FindingKind.Sast`):
  - rule id `eslint/` + ESLint's rule id (`eslint/no-unused-vars`, `eslint/@typescript-eslint/no-explicit-any`);
  - ESLint errors are `Medium` and warnings `Low`, so the default gate (no new critical or high issues) does not fail
    on lint alone;
  - the help link is the report's (`json-with-metadata`, http(s) only), else the ESLint or typescript-eslint rule page;
  - the fingerprint is the rule id, the path and the code of the reported lines (at most 20), never line numbers;
  - parse errors (`fatal` messages, no rule id) are counted in the log, not reported as issues;
  - files outside the repository, excluded (`--exclude`, the project's exclusions) or git-ignored are left out.
- **Everything else is shared.** ESLint findings go through the same rule switches, severity overrides, snippets
  (masked), uploads, gate and merge request comments as built-in rules. The server needs no change to accept them; the
  dashboard groups them under "ESLint" (`RuleGroups`).

## Consequences

- ESLint rules are not in the rule catalog (they come from each project's configuration, not from plugins), so
  Settings → Rules does not list them and cannot turn them off or change their severity; the ESLint configuration
  does that. A rule id the project turns off through the API is still honored.
- A report from a different commit than the scan gives wrong lines and fingerprints, which Lydius cannot detect.
- Editing a reported line changes its fingerprint, so the issue shows as fixed and new again, as with other rules.
- Other linters can follow the same path; SARIF would cover many tools at once and is the likely next format.
