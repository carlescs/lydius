# Lydius.Analyzers.CSharp

Roslyn-based checks for C#. `ProjectLoader` opens the repository's solution (or projects) with
MSBuild for full type information, and falls back to compiling the files against the .NET framework
when MSBuild cannot load them. See `docs/adr/0008-csharp-sast.md`, `docs/adr/0023-more-csharp-rules.md`,
`docs/adr/0024-regex-dos-and-null-dereference.md` and `docs/adr/0034-async-void.md`.

| Rule | Severity | Finds |
| --- | --- | --- |
| `csharp/sql-injection` | High | SQL built by concatenation, interpolation, `string.Format` or `StringBuilder` passed to ADO.NET, EF Core raw SQL or Dapper |
| `csharp/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, credential parameters and connection strings |
| `csharp/weak-hash` | Medium | MD5 and SHA-1 |
| `csharp/binary-formatter` | Critical | `Deserialize` on `BinaryFormatter` and other `IFormatter`s |
| `csharp/tls-validation-disabled` | High | Certificate validation callbacks that always return true |
| `csharp/command-injection` | High (Medium for arguments of a program that is not a shell) | File names and argument strings built from runtime values passed to `Process.Start` or `ProcessStartInfo` |
| `csharp/weak-cipher` | High (Medium for Triple DES and ECB) | DES, RC2, Triple DES and the ECB mode |
| `csharp/xxe` | High (Medium for DTD processing) | `XmlUrlResolver` on XML parsers, `DtdProcessing.Parse` |
| `csharp/insecure-random` | Medium | `System.Random` making tokens, passwords, keys, salts or codes |
| `csharp/jwt-validation-disabled` | High (Medium for lifetime checks) | `TokenValidationParameters` accepting unsigned, unverified or expired tokens |
| `csharp/regex-dos` | Medium | Regexes without a timeout whose pattern is built from runtime values (not escaped) or nests quantifiers |
| `csharp/null-dereference` | Low | Locals, parameters and call results that may be null where they are dereferenced (compiler warning CS8602, also in projects with nullable analysis off) |
| `csharp/async-void` | Medium | `async void` methods, local functions and lambdas converted to void-returning delegates (excluding event handlers) |
