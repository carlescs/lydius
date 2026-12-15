# 0048 — Changing the severity of rules, server-wide and per project

Status: accepted (extends ADR 0040 and ADR 0043; ADR 0069 turns rules on and off in the same layers)

## Context

Each rule's severity is fixed by its plugin. Teams disagree with some of them (a weak hash in a build tool is not
"medium" for everybody; a hard-coded credential may be "critical" for a payments service), and the severity drives
the quality gate, the dashboard's counts and the pull request comments. Turning a rule off (ADR 0020) is too blunt,
and dismissing findings one by one does not scale.

## Decision

- **Two maps, rule id → severity.** `ServerSettings.SeverityOverrides` holds the server-wide overrides and
  `Project.SeverityOverrides` the project's (both `jsonb`, `{}` by default, severities by name). For a finding the
  project's override wins, then the server-wide one, then the plugin's severity (`SeverityOverrides.Merge`).
- **Rolling back is removing the entry.** A rule left out of the server-wide map gets its own severity again; one
  left out of a project's map inherits the server-wide override. The server-wide map does not store a value equal to
  the rule's own severity. A project does: choosing the same severity as the one it inherits pins it, so a later
  server-wide change does not reach that project.
- **Dependency advisories are left alone.** `sca/vulnerable-dependency` cannot be overridden (400): each advisory
  carries its own severity from OSV, and one value for all of them would hide that.
- **Validation follows rule settings (ADR 0040).** Unknown rules and severities are rejected; overrides of rules
  whose plugin is not loaded are kept, also when the client leaves them out.
- **API.**
  - `GET/PATCH /api/admin/settings` reads and replaces `severityOverrides`.
  - `PATCH /api/admin/projects/{id}` replaces the project's `severityOverrides`; other fields leave them alone.
  - `GET /api/projects/{id}` returns `severityOverrides` (the project's) and `defaultSeverityOverrides` (the
    server-wide ones, which the dashboard shows as inherited).
  - `GET /api/project/rules` returns the merged map in `severityOverrides`.
- **Applied when findings are reported.** The CLI applies the merged map right after analysis, before snippets are
  collected, so its log, check runs and pull request comments show the new severities. The server applies it again
  on upload, so older CLIs get the same result. Fingerprints do not include the severity, so issues keep their
  identity.
- **Dashboard.** Settings → Rules gets a severity picker per rule ("Default (High)" rolls back), **Reset all to
  defaults** and **Save severities**. A project's Rules tab gets the same picker ("Inherit (…)" rolls back, showing
  what is inherited) and **Inherit all severities**, saved with the other rule changes.
- **The picker shows colours.** `app-severity-select` is a select-only combobox (WAI-ARIA pattern) on a CDK
  overlay, not a native `<select>`, whose options cannot be coloured in every browser: the button and every option
  show the severity badge, and the keyboard works as in a `<select>` (arrows, Home, End, Enter, Space, Escape).

## Consequences

- Changes apply from the next scan. Stored analyses keep the severities, counts and gates they were scanned with,
  as with turning rules off and changing the gate.
- A new issue whose severity was raised can fail the gate of the next scan; one that was lowered stops counting
  for conditions above its new severity.
