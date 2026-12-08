# Lydius.Rules.TypeScript

The first-party TypeScript and JavaScript rule plugin (`lydius.typescript`, ADR 0040, ADR 0042). Each rule is a class
implementing `ITypeScriptRule` with a `[LydiusRule]` attribute; the CLI loads the plugin from
`plugins/Lydius.Rules.TypeScript/` and runs the rules with `TypeScriptAnalyzer`. Add a rule by adding a class here,
with positive and near-miss cases in `tests/Lydius.Rules.TypeScript.Tests/RuleTests.cs` and its id in the
`PluginTests` snapshot, and check it for false positives against third-party code by running the analyzer directly on `web/node_modules`
(scans never include `node_modules`).

| Rule | Severity | Finds |
| --- | --- | --- |
| `typescript/code-injection` | High | `eval` and `new Function` with code that is not a constant, string timers built at run time, Node's `vm` module |
| `typescript/command-injection` | High | Shell commands built from runtime values, run by `child_process` (`exec`, or `spawn`/`execFile` with `shell: true`), shelljs or execa |
| `typescript/xss` | High (Medium when the value's origin is unknown) | `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `dangerouslySetInnerHTML`, `bypassSecurityTrust*` |
| `typescript/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, properties, fields and object keys, and in connection strings |

`StringFlow` decides whether a string is built at run time (templates, `+`, `concat`/`join`, through local
variables); sinks are found through `TsSyntaxTree.Resolve`, so only `child_process`'s `exec` counts as a command.
