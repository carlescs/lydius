# Lydius.Analyzers.CSharp

Roslyn-based checks for C#. `ProjectLoader` opens the repository's solution (or projects) with
MSBuild for full type information, and falls back to compiling the files against the .NET framework
when MSBuild cannot load them. See `docs/adr/0008-csharp-sast.md`, `docs/adr/0023-more-csharp-rules.md`,
`docs/adr/0024-regex-dos-and-null-dereference.md`, `docs/adr/0034-async-void.md`,
`docs/adr/0035-cwe-top-25-rules.md`, `docs/adr/0036-temp-file-and-cyclomatic-complexity-rules.md`, `docs/adr/0038-nested-ternary-rule.md` and
`docs/adr/0039-async-and-disposable-rules.md`.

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
| `csharp/xss` | High (Medium for unbuilt variables in raw HTML helpers) | Unencoded runtime values in `Html.Raw`, `HtmlString`, `MarkupString`, `Content(…, "text/html")` or `Response.WriteAsync` |
| `csharp/csrf-disabled` | High (Medium on `[ApiController]` and `DisableAntiforgery()`) | `[IgnoreAntiforgeryToken]` on controllers, Razor pages or state-changing actions, and `DisableAntiforgery()` on non-GET endpoints |
| `csharp/path-traversal` | High | Request inputs in `File`, `Directory`, `FileStream` or `PhysicalFile` without `Path.GetFileName` or a `GetFullPath` + `StartsWith` check, and `ZipArchiveEntry.FullName` Zip Slip |
| `csharp/code-injection` | High | Dynamic code or expressions built from runtime values or request inputs in `CSharpScript`, `CodeDomProvider`, `DataTable.Compute` or `DynamicExpressionParser` |
| `csharp/unrestricted-file-upload` | High | Uploaded `IFormFile` or `HttpPostedFile` saved using its client-supplied `FileName` without an extension allowlist check |
| `csharp/unbounded-stackalloc` | Medium | `stackalloc` inside a loop, over 8,192 elements or with an unbounded runtime length |
| `csharp/input-validation-disabled` | Medium | `SuppressModelStateInvalidFilter = true`, `ModelValidatorProviders.Clear()`, `[ValidateInput(false)]` and `[AllowHtml]` |
| `csharp/permissive-cors` | High (Medium without credentials) | `CorsPolicyBuilder.SetIsOriginAllowed` accepting all origins, `AllowAnyOrigin()` and `[EnableCors("*")]` |
| `csharp/sensitive-data-exposure` | Medium | `UseDeveloperExceptionPage()`, `EnableSensitiveDataLogging()` and detailed SignalR/Blazor errors outside a development check |
| `csharp/ssrf` | High (Medium for unescaped path/query on a fixed host) | Outbound `HttpClient` or `HttpRequestMessage` requests in HTTP handlers with caller-controlled URLs or unescaped segments |
| `csharp/request-size-limit-disabled` | Medium | `[DisableRequestSizeLimit]`, `MaxRequestBodySize = null`, `[RequestSizeLimit(long.MaxValue)]` and unbounded `MultipartBodyLengthLimit` |
| `csharp/insecure-temp-file` | Medium | `Path.GetTempFileName()`: predictable names in a shared folder; use `Path.GetRandomFileName()` in a private directory |
| `csharp/cyclomatic-complexity` | Low | Methods, constructors and operators with a cyclomatic complexity above the project's maximum (15 unless the project sets another; `CyclomaticComplexity.Of` counts the decision points) |
| `csharp/nested-ternary` | Low | Conditional (`?:`) expressions nested inside another conditional expression, including chained ternaries |
| `csharp/sync-over-async` | Medium (Low outside async functions) | `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, `Task.WaitAll/WaitAny` on unfinished tasks, and `Thread.Sleep` in async functions |
| `csharp/unobserved-task` | Low | Calls returning a `Task`/`ValueTask` that are neither awaited nor kept (`_ = …` marks fire-and-forget on purpose) |
| `csharp/undisposed-local` | Low | Disposable objects created without `using` and never disposed, returned or passed on, and objects used once and dropped |
| `csharp/undisposed-field` | Low | Disposable fields a class creates itself, when the class is not `IDisposable` or its `Dispose` leaves them out |
