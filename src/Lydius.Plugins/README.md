# Lydius.Plugins

The rule plugin contract and loader (ADR 0040). A plugin is an assembly with rules that describe themselves;
the CLI loads it to run its rules and the server reads its metadata to list them.

## Writing a plugin

1. Create a class library that references `Lydius.Plugins` and the analyzer whose rules it adds
   (`Lydius.Analyzers.CSharp` for `ICSharpRule`, `Lydius.Analyzers.Secrets` for `ISecretRule`) with
   `Private="false"`, because the host provides those assemblies.
2. Mark the assembly: `[assembly: LydiusPlugin("acme.rules", "Acme rules", "What the rules find.")]`.
   Plugin ids, and the rule ids in them, must be unique among the plugins loaded.
3. Give each rule class a `[LydiusRule(id, kind, name, severity, description, HelpUri = ..., Group = ...)]` attribute.
   `Id`, `Severity` and `HelpUri` of `ICSharpRule`/`ISecretRule` come from it. `Group` (optional, such as
   `"Injection"`) lists related rules together in the dashboard (ADR 0051).
4. Add settings with `[RuleParameter(name, type, label, description, Default = ..., Minimum = ..., Maximum = ...,
   Options = ...)]`. The dashboard builds a form field for each one on the project's Rules tab. The rule reads the
   values through a constructor that takes `RuleParameters`; values that are missing or invalid fall back to the default.
5. Copy the built assembly (and any private dependencies) to `plugins/<name>/` next to the CLI and the API, or to
   the folder named by `--plugins`, `LYDIUS_PLUGINS` or `Lydius:Plugins:Path`. The server notices the change and
   picks it up on its own, or when an admin clicks **Reload plugins** in Settings → Rules.

The server reads plugins with `MetadataLoadContext` and never runs their code. The CLI loads each plugin into a
collectible `AssemblyLoadContext` and unloads it once the analysis is done.
