# Lydius.Analyzers.CSharp

Roslyn-based checks for C#. `ProjectLoader` opens the repository's solution (or projects) with
MSBuild for full type information, and falls back to compiling the files against the .NET framework
when MSBuild cannot load them. See `docs/adr/0008-csharp-sast.md`.

| Rule | Severity | Finds |
| --- | --- | --- |
| `csharp/sql-injection` | High | SQL built by concatenation, interpolation, `string.Format` or `StringBuilder` passed to ADO.NET, EF Core raw SQL or Dapper |
| `csharp/hardcoded-credential` | High (Low for local connection strings) | String literals in password/secret/token variables, credential parameters and connection strings |
| `csharp/weak-hash` | Medium | MD5 and SHA-1 |
| `csharp/binary-formatter` | Critical | `Deserialize` on `BinaryFormatter` and other `IFormatter`s |
| `csharp/tls-validation-disabled` | High | Certificate validation callbacks that always return true |
