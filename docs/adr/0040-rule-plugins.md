# 0040 — Rules as self-describing plugins

Status: accepted (supersedes the rule catalog of ADR 0020; replaces the project maximum of ADR 0036)

## Context

Adding a rule meant changing three things that had to agree: the rule class, the analyzer's hard-coded list
(`CSharpAnalyzer.DefaultRules`, `SecretRules.All`) and the hand-written `RuleCatalog` in `Lydius.Core`, which
tests kept in sync. The server could not discover rules, and the one configurable rule (cyclomatic complexity)
had its own column, contract field and form input.

## Decision

- **Plugins.** `src/Lydius.Plugins` defines the contract.
  - `[assembly: LydiusPlugin(id, name, description, ApiVersion = 1)]` marks a plugin assembly.
  - `[LydiusRule(id, kind, name, severity, description, HelpUri)]` describes each rule.
  - `[RuleParameter(name, type, label, description, Default, Minimum, Maximum, Options)]` describes each setting;
    the types are integer, number, boolean, string and choice.
  - Metadata is read through `CustomAttributeData`, so the same code serves the CLI (loaded types) and the server
    (`MetadataLoadContext`).
- **The built-in rules are plugins.** The rules move to `src/Lydius.Rules.CSharp` (`lydius.csharp`) and
  `src/Lydius.Rules.Secrets` (`lydius.secrets`). The analyzers keep the hosts (`CSharpAnalyzer`, `SecretsAnalyzer`)
  and take their rules as arguments. Rule ids and fingerprints do not change.
  `sca/vulnerable-dependency` stays a built-in entry of the registry.
- **Discovery.** Each plugin lives in its own subfolder of a plugins folder. The folder is `plugins/` next to the
  binary by default, or `--plugins` (CLI), `Lydius:Plugins:Path` (API) or `LYDIUS_PLUGINS`.
  `build/Plugins.targets` copies the first-party plugins there on build and publish, so the CLI package and the
  API image ship them.
- **Rejected plugins are reported, not fatal.** A plugin is left out, with the reason, when:
  - its API version is not supported;
  - its plugin id is already taken;
  - one of its rule ids is already taken.
- **Loading and unloading.**
  - The CLI loads each plugin into a collectible `AssemblyLoadContext`. Assemblies the host already has (Core,
    Plugins, the analyzers, Roslyn) come from the host, so rule interfaces are shared. The CLI creates the rules,
    runs them and unloads the contexts before uploading.
  - The server never runs plugin code: it reads the attributes with `MetadataLoadContext` into plain records and
    disposes the context. A `FileSystemWatcher` (1 s debounce) and `POST /api/admin/plugins/reload` rebuild the
    registry; `GET /api/admin/plugins` lists plugins and problems.
  - `IRuleRegistry` replaces the static `RuleCatalog`. `/api/rules` gains `pluginId`, `pluginName` and `parameters`.
- **Rule settings are generic.**
  - `Project.RuleSettings` (`jsonb`, rule id → parameter → value) replaces `MaxCyclomaticComplexity`. A migration
    moves maximums other than 15 into `{"csharp/cyclomatic-complexity": {"max": n}}`.
  - Values equal to the default are not stored.
  - The admin PATCH validates values against the parameters' schema.
  - Settings and disabled ids of plugins that are not loaded are kept, not rejected, so removing a plugin and
    adding it back loses nothing.
  - `GET /api/project/rules` returns `ruleSettings`, and the CLI passes each rule its `RuleParameters`.
- **Dashboard.** The project Rules tab groups rules by plugin and builds a field for each parameter from its schema
  (`rule-parameter-field`: number, checkbox, text or select), with "Reset to default". Settings → Rules lists the
  plugins, their problems and a **Reload plugins** button.
- **Snippet masking follows the loaded secret rules.** With no secret rules loaded, the CLI warns and uploads no
  snippets (ADR 0018).

## Consequences

- Breaking: `maxCyclomaticComplexity` is gone from `PATCH /api/admin/projects/{id}`, `GET /api/projects/{id}` and
  `GET /api/project/rules`. A CLI older than this change reads no maximum and uses 15.
- Findings stored without a help URL (ADR 0037 omits default URLs) get none back while their plugin is not loaded.
- Plugins run with the CLI's full trust: only install plugins you trust.
- Per-project severity overrides could reuse the same schema-driven form later.
