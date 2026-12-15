# 0069 — Turning rules on and off, server-wide and per project

Date: 2026-12-15
Status: Accepted (replaces the rule selection of ADR 0020; follows ADR 0048)

## Context

Every rule ran on every project unless the project turned it off (ADR 0020), and only projects could choose. That suits
security rules, but not the architecture rules (`csharp/high-coupling`, `csharp/low-cohesion`, `typescript/high-coupling`,
`typescript/low-cohesion`; ADR 0068): their thresholds are opinions, `LCOM4` misjudges some designs (see ADR 0068's
known limitations), and a server upgrade that adds such findings to every project floods issue lists and can fail
quality gates. A team should opt in, and an admin who wants them everywhere should not have to visit every project.
Severities already work in layers (ADR 0048): the rule's own, a server-wide override, a project override.

## Decision

- **A rule may be off by default.** `[LydiusRule(..., EnabledByDefault = false)]` (`true` when left out). `RuleMetadata`
  reads it into `RuleDefinition.EnabledByDefault`, and `GET /api/rules` returns it as `enabledByDefault`. The four
  architecture rules are off by default.
- **Three layers, like severities.** A rule runs or not by the first that is set: the project's state, the server-wide
  state, the rule's own default. A state is `Enabled` or `Disabled` (`RuleState`, stored and sent by name).
  - **Server-wide:** `server_settings.RuleStates` (`jsonb`, rule id → state), changed with `ruleStates` on
    `GET`/`PATCH /api/admin/settings`. A state equal to the rule's own default is not stored.
  - **Per project:** `projects.RuleStates` (`jsonb`), changed with `ruleStates` on `PATCH /api/admin/projects/{id}`,
    which replaces the map; a rule left out inherits. A project may store a state equal to what it would inherit: that
    pins it against a later server-wide change. `GET /api/projects/{id}` returns `ruleStates` and the server-wide
    `defaultRuleStates`, as it does `severityOverrides` and `defaultSeverityOverrides`.
  - **Rules of plugins that are not loaded** keep their states, even when a client leaves them out (it cannot list
    them); a client may not add a state for a rule nobody knows.
- **One resolution.** `RuleSelection` (`Lydius.Plugins`) applies the layers. `RuleSelection.DisabledRules` is what the
  upload (`AnalysisScope`), the dashboard's fixed findings and `GET /api/project/rules` use, so the CLI keeps getting a
  list of the rules that do not run and needs no change; older CLIs leave those findings out too.
- **`disabledRules` is gone from the dashboard API**: `PATCH /api/admin/projects/{id}` no longer takes it and
  `GET /api/projects/{id}` no longer returns it. Only `GET /api/project/rules` (the CLI's contract) still lists rules
  that do not run.
- **Migration.** `projects.DisabledRules` is replaced: each id in it becomes a `Disabled` state, an explicit choice of
  the project. Downgrading writes the `Disabled` states back to the column; `Enabled` states have no place there and are
  dropped.
- **Dashboard.** Settings → Rules gets a Status column: a drop-down with Enabled and Disabled, the rule's own default
  marked "(default)", and a Status filter (`?status=`); states and severities are saved together ("Save rules"). The
  project's Rules tab replaces the checkboxes with a drop-down: "Inherit (Enabled|Disabled)", Enabled, Disabled; groups
  get "All inherit", "All on" and "All off". Both use native `<select>`s: unlike severities, the options need no colour.

## Consequences

- Existing projects lose the architecture findings from their next scan, unless an admin turns the rules on, for every
  project or for some. As with turning any rule off (ADR 0020), open issues stay as they are and are not counted as
  fixed; turning a rule on again does not report its findings as new where an issue is still open.
- Projects that had turned rules off keep them off even if an admin later turns them on server-wide: the migration
  cannot tell a deliberate choice from a default, so it keeps the choice. They can set those rules back to Inherit.
- API clients that sent `disabledRules` must send `ruleStates` instead (a breaking change of the admin API).
- The architecture metrics themselves (the Architecture tab) are collected whatever the rules say.
