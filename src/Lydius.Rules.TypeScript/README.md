# Lydius.Rules.TypeScript

The first-party TypeScript and JavaScript rule plugin (`lydius.typescript`, ADR 0040, ADR 0043). Each rule is a class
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
| `typescript/sql-injection` | High | SQL built from runtime values and run by `query`, `execute`, `raw`, `prepare`, `$queryRawUnsafe`… (the string must read as SQL) |
| `typescript/path-traversal` | High | Paths holding request data passed to `fs`, `res.sendFile` or `res.download` |
| `typescript/weak-hash` | Medium | MD5, MD4 and SHA-1 in `createHash`, `createHmac` and `crypto.subtle.digest` |
| `typescript/insecure-random` | Medium | `Math.random()` making tokens, passwords, keys, salts or codes |
| `typescript/prototype-pollution` | High | Recursive merges that write every key of an object without skipping `__proto__`, `constructor` and `prototype` |
| `typescript/regex-dos` | Medium | Nested quantifiers such as `(a+)+`, and `new RegExp` built from parameters or request data without escaping |
| `typescript/tls-validation-disabled` | High | `rejectUnauthorized: false`, `strictSSL: false`, a `checkServerIdentity` accepting any host, `NODE_TLS_REJECT_UNAUTHORIZED = '0'` |
| `typescript/prefer-const` | Low | `var` or `let` declarations (including `for…of`/`for…in`) that are initialized and never reassigned |
| `typescript/no-explicit-any` | Low | Types written as `any` (annotations, `as any`, type arguments and parameters); not in `declare` blocks. `ignoreRestArgs` leaves `...args: any[]` alone |

`StringFlow` decides whether a string is built at run time (templates, `+`, `concat`/`join`, through local
variables), `RequestData` whether a value comes from an HTTP request, and `Calls` names calls and functions; sinks are found through `TsSyntaxTree.Resolve`, so only `child_process`'s `exec` counts as a command.
