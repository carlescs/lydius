# 0020 — Rule catalog and rule selection per project

Status: accepted (amends ADR 0018)

## Context

Every scan ran every built-in rule. Teams need to turn off rules that do not fit a project (for example JSON Web Tokens in test fixtures, or MD5 used for non-security checksums) without suppressing each finding, and admins want to see which rules exist.

## Decision

- **A rule catalog in `Lydius.Core`** (`RuleCatalog`): id, kind, name, description, default severity and help link of each built-in rule. The API lists it without loading the analyzers (Roslyn stays out of the API image); the analyzers' tests check that their rules match the catalog (ids, severities, help links).
- **Dependency advisories are one entry**, `sca/vulnerable-dependency`: SCA findings carry the advisory id as their rule id, so they are turned off together.
- **Projects store the rules turned off** (`projects.DisabledRules`, `text[]`), not the ones turned on, so new rules run everywhere by default. Ids not in the catalog are rejected. (Replaced by ADR 0069: projects store a state per rule, Enabled or Disabled, in `projects.RuleStates`, over a server-wide state and the rule's own default.)
- **Endpoints**
  - `GET /api/rules` (signed-in user or admin key): the catalog.
  - `GET /api/projects/{id}` returns `disabledRules`; `PATCH /api/admin/projects/{id}` takes `disabledRules`, which replaces the list (`[]` turns every rule on). (Replaced by `ruleStates` in ADR 0069.)
  - `GET /api/project/rules` (project token): the CLI asks before it scans and leaves out findings of rules turned off. A server without the endpoint (404) turns nothing off.
- **The server enforces it too**: an upload's findings of rules turned off are dropped (older CLIs still send them). Their findings in the baseline do not count as fixed, and their open issues stay open and untouched, so turning a rule on again does not report its findings as new (a finding with an open issue on the branch is never new).
- **Dashboard**: **Settings → Rules** (`/settings/rules`) lists the catalog by kind. A project's settings get tabs, **General** and **Rules** (`/settings/projects/{id}?tab=rules`, page state in the query string as in ADR 0006); the Rules tab has a checkbox per rule, all on/off per kind, and saves the selection together. Tab styles move to shared `tabs`/`tab` primitives in `styles.css`.

## Consequences

- Turning a rule off applies from the next scan; analyses already stored keep their findings and gates.
- Rule options (severity overrides, per-path exclusions) and organization-wide defaults are not modelled; they could extend the same catalog later.
