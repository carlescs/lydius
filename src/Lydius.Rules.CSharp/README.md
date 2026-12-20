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
| `csharp/anonymous-unsubscribe` | Medium | Lambdas and anonymous methods removed from events with -=, which never removes anything |
| `csharp/broken-for-loop` | Medium | for loops whose update moves the counter away from its bound, or whose condition is false from the start |
| `csharp/caller-info-order` | Low | [CallerMemberName] and similar parameters followed by ordinary optional parameters |
| `csharp/collection-passed-to-itself` | Medium | Collections passed to their own AddRange, UnionWith, ExceptWith and similar methods |
| `csharp/collection-size-check` | Medium | Count, Length and Count() compared with zero so that the result is always true or always false |
| `csharp/dangerous-get-handle` | Low | SafeHandle.DangerousGetHandle without DangerousAddRef, which can use a handle after it was released |
| `csharp/debug-assert-side-effect` | Low | Debug.Assert conditions that assign, increment or call state-changing methods, which release builds skip |
| `csharp/doubled-prefix-operator` | Low | !!x and ~~x, where the second operator undoes the first |
| `csharp/duplicate-condition` | Medium | else if conditions that repeat an earlier condition of the same chain, so their branch never runs |
| `csharp/equals-without-gethashcode` | Medium | Types that override Equals(object) or GetHashCode() but not both |
| `csharp/exception-not-thrown` | Medium | Exceptions created in a statement of their own without throw |
| `csharp/finalizer-throws` | Medium | throw statements and expressions in finalizers, which crash the process |
| `csharp/flags-enum-values` | Low | [Flags] enum members whose implicit value is not zero or a single bit |
| `csharp/float-equality` | Low | == and != between floating-point values, which rounding makes unreliable |
| `csharp/identical-branches` | Medium | if/else chains, switch statements and expressions, and ?: expressions whose branches are all the same |
| `csharp/identical-operands` | Medium | Comparisons, logical and arithmetic operators with the same expression on both sides, whose result is fixed |
| `csharp/ignored-return-value` | Medium | Calls to methods without side effects (string, LINQ, immutable collections, DateTime, [Pure]) whose result is dropped |
| `csharp/infinite-recursion` | High | Properties that read or assign themselves and methods that call themselves unconditionally |
| `csharp/integer-division-to-float` | Low | Integer divisions converted to float, double or decimal, which lose the fraction before the conversion |
| `csharp/invalid-format-string` | Medium | Constant composite format strings with malformed braces or placeholders that have no argument, which throw at run time |
| `csharp/invalid-regex` | Medium | Constant Regex patterns that do not parse, which throw at run time |
| `csharp/nan-comparison` | Medium | Comparisons with double.NaN or float.NaN, which always give the same result |
| `csharp/overwritten-element` | Medium | Consecutive statements that set the same element, field or property, so the first value is never used |
| `csharp/reversed-operator` | Medium | Assignments written =+, =- or =!, which look like a mistyped +=, -= or != |
| `csharp/self-assignment` | Medium | Variables, fields and properties assigned to themselves, which changes nothing |
| `csharp/shift-out-of-range` | Low | Shifts by a constant of zero, a negative number, or the type's width or more, which do not shift as written |
| `csharp/single-iteration-loop` | Medium | Loops whose body always ends with break, return or throw, so they never repeat |
| `csharp/sql-missing-whitespace` | Medium | SQL built from string literals joined with + without a space between them |
| `csharp/thread-static-misuse` | Medium | [ThreadStatic] on instance fields, where it is ignored, and on fields with an initializer, which runs on one thread only |
| `csharp/thread-suspend-resume` | Medium | Thread.Suspend and Thread.Resume, which can deadlock the process |
| `csharp/unchecked-stream-read` | Low | Stream.Read and ReadAsync calls whose byte count is dropped, although they may read fewer bytes than asked |
| `csharp/unexpected-null-return` | Medium | return null from non-async Task methods and from ToString overrides, which callers do not expect |
| `csharp/unreleased-lock` | Medium | Monitor, ReaderWriterLockSlim, SpinLock and Mutex locks taken without a release in a finally of the same method |
| `csharp/unsafe-lock-object` | Medium | lock on Type objects, strings, non-readonly fields or objects created for the call, which do not exclude other threads reliably |
| `csharp/useless-increment` | Medium | i = i++ and return i++ on a local, where the increment is lost |
| `csharp/value-type-reference-equals` | Medium | object.ReferenceEquals called with a struct, enum or other value type, which is always false |
| `csharp/cleartext-protocol` | Medium | Unencrypted HTTP, FTP and Telnet URLs used for requests, and EnableSsl = false on SmtpClient and FtpWebRequest |
| `csharp/custom-crypto` | Medium | Classes deriving from HashAlgorithm, SymmetricAlgorithm, AsymmetricAlgorithm or KeyedHashAlgorithm |
| `csharp/empty-database-password` | High | Connection strings for a remote server that log in with an empty password |
| `csharp/hardcoded-signing-key` | High | SymmetricSecurityKey and HMAC keys fixed in the source |
| `csharp/insecure-temp-file` | Medium | Path.GetTempFileName, whose predictable file names other users can guess or pre-create |
| `csharp/predictable-iv` | High | Initialization vectors fixed in the source, set on a cipher or passed to CreateEncryptor or EncryptCbc |
| `csharp/unauthenticated-ldap` | High | DirectoryEntry and LdapConnection set to bind anonymously or without authentication |
| `csharp/unsafe-code` | Low (off by default) | unsafe blocks and members, where pointer code is not bounds-checked |
| `csharp/weak-crypto-key` | High | RSA and DSA keys shorter than 2048 bits |
| `csharp/weak-password-hashing` | High | PBKDF2 with a salt fixed in the source, under 100,000 iterations or the default iteration count |
| `csharp/weak-tls-protocol` | High | SslProtocols and SecurityProtocolType values for SSL 2/3 and TLS 1.0/1.1 |
| `csharp/world-accessible-file` | Medium | Unix file modes for other users and Windows access rules for Everyone |
| `csharp/empty-statement` | Low | Empty statements (`;`) that do nothing, often left by a stray semicolon |
| `csharp/redundant-boolean-literal` | Low | Boolean expressions comparing or combining with `true` or `false` unnecessarily |
| `csharp/collapsible-if` | Low | Nested `if` statements without `else` clauses that can be merged with `&&` |
| `csharp/inverted-boolean-check` | Low | Negated comparisons or type checks such as `!(a == b)` instead of `a != b` |
| `csharp/useless-catch` | Low | `catch` clauses that only rethrow the caught exception with `throw;` |
| `csharp/empty-method` | Low | Non-virtual, non-override methods with an empty body and no comment |
| `csharp/abstract-public-constructor` | Low | `public` constructors on `abstract` classes, which should be `protected` |
| `csharp/utility-class-constructor` | Low | Non-static classes with only `static` members and a `public` constructor |
| `csharp/non-flags-enum-bitwise` | Medium | Bitwise operators used on `enum` types without `[Flags]` |
| `csharp/redundant-jump` | Low | Redundant `return;` at the end of a `void` method or `continue;` at the end of a loop |
| `csharp/default-field-initializer` | Low | Non-const, non-readonly fields explicitly initialized to their default value |
| `csharp/too-many-parameters` | Low | Methods and constructors with more parameters than the project's maximum (7 by default) |
