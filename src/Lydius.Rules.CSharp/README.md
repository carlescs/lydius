# Lydius.Rules.CSharp

The first-party C# rule plugin (`lydius.csharp`, ADR 0040). Each rule is a class implementing `ICSharpRule`
with a `[LydiusRule]` attribute; the CLI loads the plugin from `plugins/Lydius.Rules.CSharp/` and runs the rules
with `CSharpAnalyzer`. Add a rule by adding a class here, with positive and negative cases in
`tests/Lydius.Rules.CSharp.Tests/RuleTests.cs` and its id in the `PluginTests` snapshot.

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
| `csharp/cyclomatic-complexity` | Low | Methods, constructors and operators with a cyclomatic complexity (paths through the method) above the project's maximum (15 unless the project sets another) |
| `csharp/cognitive-complexity` | Low | Methods, constructors and operators with a cognitive complexity (how hard the control flow is to read) above the project's maximum (15 unless the project sets another) |
| `csharp/nested-ternary` | Low | Conditional (`?:`) expressions nested inside another conditional expression, including chained ternaries |
| `csharp/sync-over-async` | Medium (Low outside async functions) | `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, `Task.WaitAll/WaitAny` on unfinished tasks, and `Thread.Sleep` in async functions |
| `csharp/unobserved-task` | Low | Calls returning a `Task`/`ValueTask` that are neither awaited nor kept (`_ = …` marks fire-and-forget on purpose) |
| `csharp/undisposed-local` | Low | Disposable objects created without `using` and never disposed, returned or passed on, and objects used once and dropped |
| `csharp/undisposed-field` | Low | Disposable fields a class creates itself, when the class is not `IDisposable` or its `Dispose` leaves them out |
| `csharp/disposed-object-returned` | Medium | Objects returned, alone or wrapped in a new disposable, from inside the `using` that disposes them |
| `csharp/task-outlives-using` | Medium | Tasks returned without `await` from inside a `using` whose object (or its `CancellationToken`) they still use |
| `csharp/use-after-dispose` | Medium | Methods called on a local or parameter after `Dispose`, `DisposeAsync` or a `using (x)` statement disposed it in the same block |
| `csharp/missing-base-dispose` | Low | Overrides of `Dispose(bool)`, `Dispose`, `DisposeAsync` or `DisposeAsyncCore` that never call the base class's version |
| `csharp/missing-suppress-finalize` | Low | `Dispose` and `DisposeAsync` methods of classes with a finalizer that do not call `GC.SuppressFinalize(this)` |
| `csharp/open-redirect` | Medium | `Redirect*`, `Results.Redirect`, `Response.Redirect` and `RedirectResult` targets taken from request input, without `IsLocalUrl` or a host check |
| `csharp/insecure-cookie` | Medium | `HttpOnly = false` or `Secure = false` on cookie options, `CookieSecurePolicy.None`, `HttpOnlyPolicy.None`, and session or token cookies appended without both flags |
| `csharp/type-name-handling` | High | Json.NET `TypeNameHandling` other than `None` without a `SerializationBinder`, and `JavaScriptSerializer` with a `SimpleTypeResolver` |
| `csharp/empty-catch` | Low | `catch` blocks with no statements and no comment (cancellation exceptions left out) |
| `csharp/missing-authorization` | Medium | Controller actions, Razor pages and Minimal API endpoints with neither `[Authorize]`/`RequireAuthorization()` nor `[AllowAnonymous]`/`AllowAnonymous()`, in apps that use authorization and set no fallback policy, global `AuthorizeFilter` or `RequireAuthorization()` on `MapControllers`/`MapRazorPages` |
| `csharp/todo-comment` | Info | Comments whose line starts with `TODO`, `FIXME` or `HACK` (not XML documentation comments) |
| `csharp/missing-namespace` | Low | Classes, records, structs, interfaces, enums and delegates declared in the global namespace (`partial class Program` left out) |
| `csharp/prefer-async` | Low | Synchronous calls inside an `async` function when a compatible `*Async` counterpart exists on the same type |
| `csharp/lock-on-this` | Low | `lock (this)` and `Monitor.Enter`/`TryEnter(this)`, which let code outside the class take the same lock |
