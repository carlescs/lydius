# 0069 — Rules off by default

Date: 2026-12-15
Status: Accepted (amends ADR 0020)

## Context

Every rule ran on every project unless the project turned it off (ADR 0020). That suits security rules, but not the architecture rules (`csharp/high-coupling`, `csharp/low-cohesion`, `typescript/high-coupling`, `typescript/low-cohesion`; ADR 0068): their thresholds are opinions, `LCOM4` misjudges some designs (Angular components, static classes; see ADR 0068's known limitations), and a server upgrade that adds such findings to every project floods issue lists and can fail quality gates. A team should opt in.

## Decision

- **A rule can be off by default.** `[LydiusRule(..., EnabledByDefault = false)]` (`true` when left out). `RuleMetadata` reads it into `RuleDefinition.EnabledByDefault`, and `GET /api/rules` returns it as `enabledByDefault`. The four architecture rules are off by default.
- **Projects store both choices.** `projects.DisabledRules` keeps the rules on by default that the project turned off; the new `projects.EnabledRules` (`text[]`, empty for existing projects) holds the rules off by default that it turned on. A new rule off by default is off everywhere; a new rule on by default is on everywhere, as before.
- **Clients see one list.** Everything outside the store reads `RuleSelection.DisabledRules` (`Lydius.Plugins`): the project's `DisabledRules` plus every rule off by default not in `EnabledRules`. So `GET /api/projects/{id}`, the admin `PATCH` response and `GET /api/project/rules` list the rules off by default among the rules that are off, the upload drops their findings (`AnalysisScope`), and the CLI needs no change: older CLIs leave those findings out too.
- **Writing takes the same list.** `PATCH /api/admin/projects/{id}` keeps taking `disabledRules`, the rules that should be off; `RuleSelection.Split` turns it back into the two stored lists. Leaving a rule that is off by default out of the list turns it on, and `[]` still turns every rule on. Ids of plugins that are not loaded keep their place: an id in `EnabledRules` stays there while the client, which cannot list it, leaves it out.
- **Dashboard.** The project's Rules tab and Settings → Rules mark these rules "Off by default"; their checkboxes work as before.

## Consequences

- Existing projects lose the architecture findings from their next scan. As with turning any rule off (ADR 0020), their open issues stay as they are and are not counted as fixed; turning the rules on brings their findings back without reporting them as new where an issue is still open.
- An API client that sends a `disabledRules` list it did not read first turns on every rule off by default that it leaves out. The dashboard always sends the list it read.
- The architecture metrics themselves (the Architecture tab) are collected whatever the rules say: only the threshold findings are opt-in.
- The CLI's "Rules turned off for this project" line now names the rules off by default too.
