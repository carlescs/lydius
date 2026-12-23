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
| `csharp/dropped-object` | Low | Objects created as a statement of their own and never used, although their type does nothing in its constructor that outlives it |
| `csharp/delegate-subtraction` | Low | Multicast delegates subtracted from each other (`all - (first + third)`), which removes nothing unless the second list appears in the first in the same order |
| `csharp/base-object-identity` | Low | `base.Equals` and `base.GetHashCode` called in an override whose base class is `object`: they compare references, not values |
| `csharp/static-field-order` | Medium | Static fields whose initializer reads a static field declared further down in the class: it still has its default value then |
| `csharp/datetime-primary-key` | Low | `[Key]` properties of type `DateTime` or `DateTimeOffset`: databases round them differently, so rows are not found again, and two rows may share one |
| `csharp/uninstantiable-class` | Low | Classes with only private constructors that never create themselves and have no static members: nothing can use them |
| `csharp/redundant-collection-copy` | Low | `ToCharArray()`, `ToArray()` and `ToList()` called on a string or an array only to iterate it with `foreach` |
| `csharp/optional-argument-not-passed-to-base` | Low | Overrides that call the same base method without passing an optional parameter on: the base uses its default instead of the caller's value |
| `csharp/pure-void-method` | Low | Methods marked `[Pure]` that return `void` (and have no `out` or `ref` parameter): without side effects or a result they do nothing |
| `csharp/mutable-public-field` | Low | Static fields other code can change: `public static` fields that are not `readonly`, and `readonly` ones that hold an array or a mutable collection |
| `csharp/command-from-path` | Low (off by default) | Programs started by name only (`Process.Start("git")`), which the system looks for in the folders of `PATH`: an attacker who can write to one of them runs their own |
| `csharp/accessor-of-another-field` | Medium | Getters and setters that only read or write a field named after another property of the class, usually a copy-and-paste mistake |
| `csharp/public-writable-directory` | Low | Fixed paths in folders everyone can write to (`/tmp`, `/var/tmp`, `/dev/shm`, `C:\Windows\Temp`): other users can read, replace or link the file first |
| `csharp/xml-signature-key` | High | `SignedXml.CheckSignature()` without a key or certificate: it trusts the key inside the document, so anyone can sign it again |
| `csharp/invalid-log-template` | Medium | Message templates passed to loggers with an unclosed `{` or an empty or invalid placeholder: the value is not logged, or logging throws |
| `csharp/duplicate-log-placeholder` | Medium | Message templates that name the same placeholder twice: structured logs keep only one of the two values |
| `csharp/log-template-not-constant` | Low | Interpolated or concatenated messages passed to loggers: every message is a new template, its values are not searchable, and it is built even when the level is off |
| `csharp/log-placeholder-order` | Medium | Arguments passed to a logger in another order than the placeholders that carry their names (`"{Id} {Name}", name, id`) |
| `csharp/exception-not-logged` | Low | Error and warning logs in a `catch` that do not pass the exception to the logger, so its type and stack trace are lost |
| `csharp/js-invokable-not-public` | Medium | Blazor methods marked `[JSInvokable]` that are not `public`: JavaScript cannot find them, and the call fails at run time |
| `csharp/unsupported-query-parameter-type` | Medium | Blazor `[SupplyParameterFromQuery]` properties of a type the router cannot parse from a query string: rendering throws |
| `csharp/backslash-in-route` | Medium | Route templates with a backslash (`[Route(@"api\orders")]`): URLs separate segments with `/`, so the route never matches |
| `csharp/permissive-csp` | Medium | `Content-Security-Policy` headers whose scripts may come from anywhere: `'unsafe-inline'`, `'unsafe-eval'` or `*` in `script-src` or `default-src` |
| `csharp/mismatched-lock-release` | High | `ReaderWriterLockSlim` (and `ReaderWriterLock`) entered in one mode and released only in another in the same method: the release throws and the lock stays held |
| `csharp/several-key-attributes` | Medium | Entities with `[Key]` on more than one property: EF Core refuses the model; a composite key needs `[PrimaryKey]` or `HasKey` |
| `csharp/default-value-evaluated-once` | Medium | EF Core's `HasDefaultValue` given the current time or a new GUID: it is computed once, when the model is built, so every row gets the same value |
| `csharp/cancellation-token-not-passed` | Low | Calls that leave out an optional `CancellationToken`, in a method that received one: the work goes on after the caller gave up |
| `csharp/parameter-overwritten` | Low | Parameters and caught exceptions given a new value before anything read the one that was passed |
| `csharp/hardcoded-ip` | Low | IP addresses written in the code: they cannot differ between environments and reveal the network. Loopback, documentation, broadcast addresses and version numbers are left out |
| `csharp/type-naming` | Low (off by default) | Types whose name does not start with a capital, or has an underscore in it (test classes are left out) |
| `csharp/member-naming` | Low (off by default) | Methods and properties whose name does not start with a capital, or has an underscore in it (tests, overrides and native methods are left out) |
| `csharp/type-suffix` | Low (off by default) | Classes deriving from `Exception`, `EventArgs` or `Attribute` whose name does not end so, and enums whose name ends in `Enum` or `Flags` |
| `csharp/async-suffix` | Low (off by default) | Methods that return a task and are not named `…Async`, and methods named so that do not (tests, overrides, entry points and controller actions are left out) |
| `csharp/override-default-changed` | Medium | Overrides and implementations that give an optional parameter another default than the base method: which one is used depends on the type of the variable |
| `csharp/console-output` | Low (off by default) | `Console.Write`, `Console.WriteLine`, `Console.Error` and `Trace.Write` in classes other than the entry point: servers and libraries should log |
| `csharp/file-too-long` | Low (off by default) | Files with more lines than the project's maximum (1000 unless the project sets another) |
| `csharp/method-too-long` | Low (off by default) | Methods, constructors and local functions with more lines than the project's maximum (80 unless the project sets another) |
| `csharp/complex-condition` | Low (off by default) | Expressions with more `&&`, `\|\|` and `?:` than the project's maximum (3 unless the project sets another) |
| `csharp/deep-nesting` | Low (off by default) | `if`, loops, `switch` and `try` nested deeper than the project's maximum (3 unless the project sets another) |
| `csharp/deep-inheritance` | Low (off by default) | Classes with more base classes from the same assembly than the project's maximum (5 unless the project sets another) |
| `csharp/too-many-type-parameters` | Low (off by default) | Types and methods with more generic parameters than the project's maximum (3 unless the project sets another) |
| `csharp/too-many-switch-cases` | Low (off by default) | `switch` statements with more sections than the project's maximum (30 unless the project sets another) |
| `csharp/long-switch-case` | Low (off by default) | `case` sections with more lines than the project's maximum (15 unless the project sets another) |
| `csharp/duplicate-string-literal` | Low (off by default) | String literals of 5 characters or more written more often than the project's maximum in one file (3 unless the project sets another), attributes left out |
| `csharp/public-field` | Low | Public fields of classes that are neither `const` nor `readonly`: the class cannot check or notice changes. Structs, attributes' and interop types' fields are left out |
| `csharp/redundant-parentheses` | Info | Parentheses directly inside parentheses |
| `csharp/shadowed-field` | Low | Local variables with the same name as a field or property of their class: the two are easily confused |
| `csharp/general-exception-thrown` | Low | `throw new Exception(…)`, `SystemException`, `ApplicationException` or an exception the runtime reserves (`NullReferenceException`, `IndexOutOfRangeException`…): callers cannot catch it on its own |
| `csharp/assignment-in-expression` | Low | Assignments used as a value inside a condition or a call, where they read as a comparison (chains such as `a = b = 0`, `??=`, lambdas and `while` loops are left out) |
| `csharp/obsolete-without-explanation` | Low | `[Obsolete]` without a message: callers get a warning that does not say what to use instead |
| `csharp/unused-private-member` | Low | Private methods, fields, properties, events, constructors aside, and nested types that nothing in their class names (members with attributes and partial types are left out) |
| `csharp/unread-private-field` | Low | Private fields that are only assigned: their value is never used |
| `csharp/unused-local` | Low | Local variables that nothing reads after they are declared (discards and disposables are left out) |
| `csharp/unused-parameter` | Low | Parameters of private methods and local functions that the body never names (event handlers, and names that start with `_`, are left out) |
| `csharp/unused-type-parameter` | Low | Type parameters that the type or method never names (interfaces, attributes' types and empty marker types are left out) |
| `csharp/exit-call` | Low | `Environment.Exit` and `Application.Exit` outside the entry point: `finally` blocks and other requests are cut off, and tests end with it |
| `csharp/count-instead-of-any` | Low | LINQ's `Count()` compared with zero: it goes through the whole sequence, while `Any()` stops at the first element |
| `csharp/throw-in-finally` | Medium | `throw` in a `finally` block: it replaces the exception that was on its way |
| `csharp/null-collection-returned` | Low | Methods and properties that return `null` where their type is an array or a collection: every caller must check before iterating |
| `csharp/useless-override` | Low | Overrides that do nothing but call the base method with the same arguments |
| `csharp/nested-block` | Low | Blocks of code in braces inside another block that belong to no statement: usually what is left of a condition, or a method to extract |
| `csharp/gc-collect` | Low | `GC.Collect()`: it stops every thread, promotes objects that were about to die, and rarely frees memory sooner |
| `csharp/commented-out-code` | Low | Comments that hold C# statements instead of an explanation: version control remembers old code |
| `csharp/for-as-while` | Low | `for` loops with only a condition |
| `csharp/loop-counter-changed` | Low | `for` counters assigned inside the loop's body, and loops whose update changes another variable than the condition checks |
| `csharp/ignored-test` | Low | `[Ignore]` without a reason: nobody knows when the test can run again |
| `csharp/string-concatenation-in-loop` | Low | Strings declared outside a loop and extended with `+=` in it: every turn copies the whole string |
| `csharp/null-reference-caught` | Medium | `catch (NullReferenceException)`: it hides a bug instead of checking for null |
| `csharp/reference-equality` | Low | `==` between two objects whose class overrides `Equals` but not the operator: it compares references, not values |
| `csharp/virtual-call-in-constructor` | Medium | Constructors that call a virtual or abstract method of their own class: the override runs before the derived class's constructor |
| `csharp/redundant-tostring` | Info | `ToString()` on a string, and on a part of a string concatenation |
| `csharp/duplicate-branch` | Low | Branches of an `if` chain or `switch` whose code is the same as another branch's, two statements or longer: merge their conditions, or fix the copy |
| `csharp/redundant-cast` | Info | Casts of an expression to the type it already has |
| `csharp/redundant-base-type` | Info | Classes that say they derive from `object` and enums that say they are `int` |
| `csharp/empty-class` | Low (off by default) | Classes without members, a base type or attributes |
| `csharp/log-and-rethrow` | Low (off by default) | `catch` blocks that both log an exception and throw it again: every level logs the same error |
| `csharp/protected-in-sealed` | Low | `protected` members a sealed class declares itself: nothing can derive from it to use them |
| `csharp/misleading-exception-name` | Low | Classes named `…Exception` that do not derive from `Exception`: they cannot be thrown |
| `csharp/non-short-circuit` | Medium | `&` and `\|` between two bools: the right side runs even when the left decides, which breaks checks such as `x != null & x.Ok` |
| `csharp/modulus-equality` | Medium | `x % 2 == 1` on a signed number: the remainder of a negative odd number is -1 |
| `csharp/pointless-comparison` | Medium | Unsigned numbers and chars compared with zero or less (`count >= 0`, `size < 0`): the result never changes |
| `csharp/roundabout-type-check` | Low | `typeof(T).IsAssignableFrom(x.GetType())`, `typeof(T).IsInstanceOfType(x)` and `GetType()` called on a `Type` |
| `csharp/catch-all` | Low (off by default) | `catch` and `catch (Exception)` without a filter that do not throw again: they also hide bugs such as null references |
| `csharp/swapped-arguments` | Medium | Calls that pass two variables named like the parameters of the method, but swapped (`Resize(height, width)`) |
| `csharp/virtual-event` | Medium | `virtual` events without accessors: an override gets its own list of handlers, so subscribers of one never hear the other |
| `csharp/trivial-property` | Low (off by default) | Properties whose accessors only read and write a private field |
| `csharp/could-be-static` | Low (off by default) | Private methods that use no instance member of their class |
| `csharp/collection-copied-by-property` | Low | Properties that return `ToArray()`, `ToList()` or `Clone()` of a field: readers do not expect each read to copy |
| `csharp/throwing-getter` | Low | Getters that throw an exception other than `InvalidOperationException`, `NotSupportedException`, `NotImplementedException` or `ObjectDisposedException` |
| `csharp/write-only-property` | Low | Properties with a setter and no getter: code that sets one cannot check what it holds |
| `csharp/useless-bit-operation` | Low | `x \| 0`, `x ^ 0`, `x & -1` and `x & 0`: the result is `x` or zero, whatever the value |
| `csharp/control-character-in-literal` | Low | String and character literals that hold a tab, a non-breaking space, a zero-width or another invisible character as written, not as an escape sequence |
| `csharp/misleading-indentation` | Medium | Statements after a brace-less `if`, `else` or loop that are indented like its body, but always run |
| `csharp/index-of-positive` | Medium | `IndexOf(…) > 0`: a match at the start is at 0, and is taken for no match |
| `csharp/static-written-by-instance` | Medium | Instance methods, properties and constructors that assign a static field of their class: all instances and threads share it |
| `csharp/test-without-assertion` | Low (off by default) | Test methods that call nothing named like an assertion (`Assert…`, `Should…`, `Verify…`, `Expect…`) and check nothing |
| `csharp/test-class-without-tests` | Medium | Classes marked `[TestClass]` or `[TestFixture]` that hold no test method (base classes and abstract classes are left out) |
| `csharp/constant-assertion` | Low | `Assert.True(true)`, `Assert.Equal(true, x)` and similar: the first checks nothing, the second reads better as `Assert.True(x)` |
| `csharp/repeated-condition` | Low | Two `if` statements in a row with the same condition, when the first changes nothing the condition reads |
| `csharp/sleep-in-test` | Low | Tests that wait a fixed time with `Thread.Sleep`: slow when it is long enough, and flaky when it is not |
| `csharp/field-could-be-readonly` | Low | Private fields assigned only where they are declared or in a constructor (structs, partial types and `volatile` fields are left out) |
| `csharp/dispose-without-interface` | Low | Public `Dispose()` methods of types that do not implement `IDisposable`: `using` does not call them |
| `csharp/incomplete-assertion` | Medium | Fluent assertions that stop before the check: `x.Should();`, `Assert.That(x);` with one non-boolean value, `Check.That(x);` |
| `csharp/roundabout-linq` | Low | `Where(…).Any()`, `Where(…).First()` and the like, whose condition the last method takes itself |
| `csharp/reflection-of-private-members` | Low (off by default) | `BindingFlags.NonPublic`: it goes around a class's access rules, and breaks when a private name changes |
| `csharp/type-test-on-this` | Medium | `this is Derived`: a base class that asks which subclass it is; a virtual member lets each subclass answer |
| `csharp/unused-stringbuilder` | Low | Local `StringBuilder`s that are filled but whose text is never used |
| `csharp/repeated-order-by` | Medium | `OrderBy(…).OrderBy(…)`: the second sorts everything again and the first is lost as a key; `ThenBy` was meant |
| `csharp/missing-configure-await` | Low (off by default) | Awaited tasks without `ConfigureAwait(false)`: libraries used from an application with a synchronization context can deadlock |
| `csharp/foreach-hidden-cast` | Medium | `foreach` variables of a more specific type than the elements: the loop casts each element and can throw at run time |
| `csharp/shadowed-outer-member` | Low | Members of a nested class named like a `static` or `const` member of the class around it |
| `csharp/caller-info-argument` | Low | Arguments passed for `[CallerMemberName]`, `[CallerFilePath]` or `[CallerLineNumber]` parameters: the compiler fills them in with the true values |
| `csharp/ignored-setter-value` | High | `set`, `init`, `add` and `remove` accessors with a body that never uses `value`: what the caller assigns is lost |
| `csharp/unused-return-value` | Low | Private methods that return a value which every call in the class drops |
| `csharp/duplicate-cast` | Low | `if (x is T)` whose body casts `x` to `T`: a pattern (`x is T t`) does both at once |
| `csharp/redundant-constructor` | Info | A public parameterless constructor that is empty and the only one, and `: base()` without arguments |
| `csharp/default-argument` | Info (off by default) | Arguments that repeat the default value of the last optional parameters |
| `csharp/empty-string-comparison` | Info (off by default) | `s == ""` and `s.Equals("")`: `string.IsNullOrEmpty` says it, and covers `null` |
| `csharp/private-class-not-sealed` | Low (off by default) | Private nested classes and records nothing derives from: sealing them states it and makes calls faster |
| `csharp/empty-namespace` | Info | Namespaces with nothing in them |
| `csharp/params-changed-in-override` | Low | Overrides that add or drop `params`: the compiler keeps the base method's, so what this one says is not true |
| `csharp/event-never-raised` | Low | Events their class only declares: subscribers wait for something that never comes (interface members, abstract events and overrides are left out) |
| `csharp/could-be-const` | Info (off by default) | Private `static readonly` fields of numbers, strings and bools whose value the compiler knows |
| `csharp/this-escapes-constructor` | Medium (off by default) | Constructors that hand `this` to another object, which can use it before it is complete |
| `csharp/constant-method` | Info (off by default) | Private or static methods without parameters whose whole body returns a literal |
| `csharp/swapped-assertion-arguments` | Low | `Assert.Equal(actual, 3)`, `Assert.AreEqual(actual, 3)`: the constant comes first, or a failure reads the wrong way round |
| `csharp/logger-of-another-class` | Low | `ILogger<Other>` injected in a constructor, or `LogManager.GetLogger(typeof(Other))`: messages show up under the wrong class |
| `csharp/expected-exception-attribute` | Low | `[ExpectedException]` passes whichever line of the test throws; `Assert.ThrowsException` checks one call |
| `csharp/invalid-test-signature` | Medium | Test methods that are not `public`, or are `async void`: the runner skips them or misses their failures (xUnit runs non-public ones only with an analyzer error) |
| `csharp/check-before-same-assignment` | Info | `if (x != value) x = value;` on a local or field: assigning alone gives the same result (property setters, which may do more, are left out) |
| `csharp/rethrow-loses-stack` | Medium | `throw ex;` in the `catch` that caught it: the stack trace starts again here. `throw;` keeps it |
| `csharp/redundant-default-case` | Info | `default:` sections with only `break`, and `case` labels that fall through to `default` |
| `csharp/not-implemented` | Info | `throw new NotImplementedException()`: code that is still to be written |
| `csharp/hidden-exception-type` | Low | Exception classes that are not `public`, deriving straight from `Exception`, in a public class or namespace of a library: callers can only catch the base type |
| `csharp/equality-operator-on-class` | Low (off by default) | `operator ==` on classes that are neither records nor comparable: readers expect it to compare references |
| `csharp/unexpected-throw` | Medium | `Equals`, `GetHashCode`, `ToString`, `Dispose`, static constructors, `==`, `!=` and implicit conversions that throw |
| `csharp/redundant-params-array` | Info | `M(new[] { a, b })` where `M(a, b)` does the same |
| `csharp/empty-finalizer` | Low | Finalizers that do nothing: each object still waits in the finalizer queue and lives longer |
| `csharp/assembly-load-from` | Low | `Assembly.LoadFrom`, `LoadFile` and `LoadWithPartialName`: the same assembly can be loaded twice, or another version than expected |
| `csharp/equals-without-iequatable` | Low | Classes and structs with a public `Equals(T)` for their own type that do not implement `IEquatable<T>`: collections do not call it |
| `csharp/wrong-argument-name` | Medium | `ArgumentException`, `ArgumentNullException` and `ArgumentOutOfRangeException` created with a parameter name the method does not have, or with the message where the name goes |
| `csharp/irregular-digit-groups` | Low | Numbers whose `_` separators make groups of different sizes (`1_00_000`): a digit is probably missing |
| `csharp/exposed-list` | Low (off by default) | Public methods and properties that return or take `List<T>`, and public collection properties with a public setter |
| `csharp/joined-conditionals` | Medium | `} if (…)` on one line: it reads as `else if`, but always runs |
| `csharp/attribute-without-usage` | Low | Attribute classes that do not say where they may be used |
| `csharp/missing-braces` | Low (off by default) | `if`, `else`, `for`, `foreach`, `while` and `using` whose body is a statement without braces |
| `csharp/else-if-without-else` | Info (off by default) | `if … else if` chains that end without an `else`: nothing says what happens when no condition holds |
| `csharp/switch-without-default` | Low (off by default) | `switch` statements without a `default` section: a new value is ignored in silence |
| `csharp/small-switch` | Info (off by default) | `switch` statements with fewer than three sections: an `if` is shorter |
| `csharp/nested-switch` | Low (off by default) | `switch` statements inside another `switch` |
| `csharp/several-declarations` | Info (off by default) | Declarations of two or more variables or fields at once (`int a, b;`), other than in a `for` |
| `csharp/increment-in-expression` | Low (off by default) | `++` and `--` mixed with other operators or in arguments (array indexes are left out): the order of evaluation decides the result |
| `csharp/hardcoded-uri` | Info (off by default) | String literals that hold an absolute file path or an `http(s)` URL with a host other than localhost, assigned to a variable or field named like an address |
| `csharp/comparable-without-operators` | Low (off by default) | Classes and structs that implement `IComparable<T>` but do not override `Equals` or overload `<` and `>` |
| `csharp/flags-zero-name` | Info (off by default) | `[Flags]` enums whose member with the value 0 is not called `None` |
| `csharp/static-in-generic-type` | Low (off by default) | Static fields of generic classes that do not depend on the type parameter: there is one for each `T`, not one for all |
| `csharp/dispose-pattern` | Low (off by default) | Unsealed classes that implement `IDisposable` themselves and own a finalizer or can be derived from, without a `protected virtual void Dispose(bool)` |
| `csharp/empty-interface` | Low (off by default) | Interfaces without members that extend at most one other: an attribute marks a type better |
| `csharp/unsealed-equatable` | Low (off by default) | Unsealed classes that implement `IEquatable<T>` for themselves: `a.Equals(b)` and `b.Equals(a)` can differ for a derived class |
| `csharp/unsealed-attribute` | Info (off by default) | Attribute classes that are neither `sealed` nor `abstract`: looking them up also searches for derived ones |
| `csharp/missing-string-comparison` | Low (off by default) | `StartsWith`, `EndsWith`, `IndexOf`, `Compare`, `ToUpper`, `ToLower`, `Parse` and `ToString(format)` calls that leave the culture out, although an overload takes it: the result depends on the machine |
| `csharp/parse-without-culture` | Low (off by default) | `DateTime.Parse`, `TryParse` and their `DateOnly`, `TimeOnly`, `DateTimeOffset` and `TimeSpan` counterparts without a format provider: 03/04 is March on one server and April on another |
| `csharp/local-time-stored` | Low (off by default) | `DateTime.Now`, `DateTime.Today` and `DateTimeOffset.Now`: local times jump with daylight saving, and tests cannot set them |
| `csharp/datetime-without-kind` | Low (off by default) | `new DateTime(…)` without a `DateTimeKind`: conversions guess whether it is local or UTC |
| `csharp/overloads-apart` | Info (off by default) | Overloads of a method with other members between them |
| `csharp/identical-methods` | Low | Methods of a class whose body, two statements or longer, is the same as an earlier method's |
| `csharp/null-check-with-is` | Info | `x != null && x is T`: `is` is already false for `null` |
| `csharp/null-event-arguments` | Low | Events raised with `null` as their arguments, or as the sender of an instance event: handlers do not expect it |
| `csharp/extension-on-object` | Low | Extension methods for `object`: they show up on every value in the code base |
| `csharp/late-iterator-check` | Low (off by default) | Iterator methods that check their arguments: with `yield`, nothing runs until the caller iterates, so the exception comes from somewhere else |
| `csharp/late-async-check` | Info (off by default) | Public `async` methods that check their arguments: the exception is stored in the task and only seen when someone awaits it |
| `csharp/default-case-in-the-middle` | Low | `default` sections that are neither the first nor the last |
| `csharp/debugger-display-member` | Low | `[DebuggerDisplay("{Name}")]` with a member the type does not have: the debugger shows an error instead |
| `csharp/empty-guid-creation` | Low | `new Guid()` gives the empty GUID, not a new one |
| `csharp/substring-before-search` | Info | `s.Substring(n).IndexOf(…)`: the overload with a start index searches without copying |
| `csharp/empty-comment` | Info | Comments without text, other than the blank lines of a longer comment |
| `csharp/value-task-misuse` | Medium | `ValueTask` results read with `.Result` or `.GetAwaiter().GetResult()` before they complete, and `ValueTask` locals awaited twice: the source may have been reused |
| `csharp/clock-for-timing` | Low | Durations computed from two readings of `DateTime.Now` or `UtcNow`: the clock can be set back or jump; `Stopwatch` cannot |
| `csharp/unix-epoch` | Info | `new DateTime(1970, 1, 1…)` instead of `DateTime.UnixEpoch` |
| `csharp/list-method` | Info (off by default) | `FirstOrDefault(…)`, `Any(…)` and `All(…)` on a `List<T>`: `Find`, `Exists` and `TrueForAll` do it without an enumerator |
| `csharp/filter-after-sort` | Low | `OrderBy(…).Where(…)`: the elements that are left out are sorted too |
| `csharp/linq-instead-of-index` | Info (off by default) | `First()`, `Last()` and `ElementAt(i)` on arrays and lists, which an index reads directly |
| `csharp/sorted-set-min-max` | Low | `Min()` and `Max()` on a `SortedSet<T>` go through every element; its `Min` and `Max` properties do not |
| `csharp/single-character-string` | Info | `s.StartsWith("a")`: the overload that takes a `char` is faster and does not depend on the culture |
| `csharp/captured-dictionary-key` | Info | Lambdas given to `GetOrAdd` and `AddOrUpdate` that use the variable passed as the key: the lambda gets the key as its parameter, without an allocation |
| `csharp/linked-list-ends` | Info | `First()` and `Last()` on a `LinkedList<T>`: its `First` and `Last` properties answer at once, while LINQ's `Last()` goes through the list |
| `csharp/any-instead-of-contains` | Info | `Any(x => x == value)`: `Contains(value)` says it, and sets answer without a search |
| `csharp/absolute-action-route` | Low | Action route templates that start with `/` or `~/` in a controller with its own `[Route]`: the controller's prefix is dropped |
| `csharp/api-controller-base` | Info | `[ApiController]` classes that derive from `Controller` and return no view: `ControllerBase` is what they need |
| `csharp/http-client-per-request` | Medium | `new HttpClient()` in a controller action or Minimal API handler: each one opens its own connections, and the machine runs out of ports under load |
| `csharp/action-without-verb` | Low | Public actions of `[ApiController]` classes with a `[Route]` but no `[HttpGet]`, `[HttpPost]`…: they answer every method |
| `csharp/model-state-not-checked` | Medium (off by default) | Controller actions that bind a class from the request, in a controller without `[ApiController]`, and never read `ModelState` |
| `csharp/lowercase-long-suffix` | Low | `10l`: the letter looks like the digit 1 |
| `csharp/goto` | Low | Jumps to a label (`goto case` and `goto default` are left out) |
| `csharp/parameter-renamed-in-override` | Low | Overrides whose parameters are named differently than in the base method: named arguments work through one type and not the other |
| `csharp/unassigned-field` | Low | Private fields that are read but that nothing ever sets: they always hold the default value |
| `csharp/overwritten-assignment` | Low | Locals assigned in one statement and again in the next, which does not read them: the first value is lost |
| `csharp/unchecked-sum` | Low | LINQ's `Sum` inside `unchecked`: it always checks for overflow, so it throws all the same |
| `csharp/varargs` | Info | Methods that take `__arglist` instead of `params` |
| `csharp/coverage-exclusion-without-reason` | Info (off by default) | `[ExcludeFromCodeCoverage]` without a `Justification` |
| `csharp/empty-block` | Low | Blocks of `if`, `else`, loops, `using`, `lock` and `finally` with nothing in them, not even a comment |
| `csharp/magic-number` | Info (off by default) | Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean |
| `csharp/suppressed-warning` | Info (off by default) | `#pragma warning disable` and `[SuppressMessage]`, to find them all |
| `csharp/field-as-local` | Low | Private fields that one method uses, and always sets before it reads them |
| `csharp/abstract-class-as-interface` | Info (off by default) | Without fields, a constructor or a method with a body, an interface says the same and can be added to any class |
| `csharp/number-without-separators` | Info (off by default) | Numbers of seven digits or more without `_`: `1000000` or `10000000`? |
| `csharp/keyword-as-name` | Low | Variables, parameters and members called `async` or `await`, which read as the keywords |
| `csharp/mergeable-try` | Info | `try` statements right after each other whose `catch` and `finally` parts are the same |
| `csharp/array-covariance` | Low | `object[] a = new string[1]`: `a[0] = 1` then throws an `ArrayTypeMismatchException` |
| `csharp/redundant-modifier` | Info | `sealed` on a member of a sealed class |
| `csharp/public-constant` | Info (off by default) | The compiler copies a `public const` into the programs that use it: they keep the old value until they are built again |
| `csharp/multidimensional-array` | Info (off by default) | `int[,]`, and `int[][]` as a parameter of a public method: hard to fill in and to pass on |
| `csharp/cast-to-implementation` | Info (off by default) | `(List<int>)collection`: it breaks when somebody passes another implementation |
| `csharp/useless-suppress-finalize` | Info | `GC.SuppressFinalize(this)` in a sealed class without a finalizer, and outside `Dispose` |
| `csharp/roundabout-null-default` | Info | `a != null ? a : b`, and `if (a == null) { a = b; }` |
| `csharp/loop-as-linq` | Info (off by default) | `foreach` whose whole body is an `if`: `Where` says so in the first line |
| `csharp/overlapping-overloads` | Low | A method with default values next to an overload without those parameters: calls without them take the overload, and the defaults are never used |
| `csharp/redundant-property-name` | Info | `new { Name = user.Name }`, where `new { user.Name }` gives the same |
| `csharp/misused-parameter-attribute` | Low | `[Optional]` on `ref` and `out` parameters, `[DefaultParameterValue]` without `[Optional]`, and `[DefaultValue]` on a parameter |
| `csharp/format-without-arguments` | Info | `string.Format("text")` and `$"text"` without a placeholder |
| `csharp/overwritten-initializer` | Low | Fields and properties with an initial value that the only constructor sets again |
| `csharp/parameter-named-like-method` | Info (off by default) | `void Name(string name)`: the call reads twice |
| `csharp/out-parameter` | Info (off by default) | `out` and `ref` parameters of public methods. `Try…` methods and `Deconstruct` are left out |
| `csharp/unusual-indexer` | Info (off by default) | Indexers that take something else than a number, a text, an `Index`, a `Range`, a `Guid`, an enum or a type parameter |
| `csharp/struct-without-equatable` | Info (off by default) | Public structs that do not implement `IEquatable<T>`: `Equals` and dictionaries then compare them by reflection |
| `csharp/get-executing-assembly` | Info (off by default) | It looks through the call stack; `typeof(MyType).Assembly` is known at once |
| `csharp/event-handler-signature` | Info (off by default) | Events whose delegate does not take `(object sender, … e)`, and delegates of that form where `EventHandler<T>` would do |
| `csharp/outdated-base-type` | Low | Classes deriving from `CollectionBase`, `DictionaryBase`, `ReadOnlyCollectionBase`, `ApplicationException`, `Hashtable`, `ArrayList`, `Queue`, `Stack`, `SortedList` or `XmlDocument` |
| `csharp/static-constructor` | Info | Written as initial values, the class needs no check on every access |
| `csharp/disposed-twice` | Low | `Dispose` in a `using` that calls it at its end |
| `csharp/uri-as-string` | Info (off by default) | Public parameters, return values and properties named `…Url` or `…Uri` of the type `string` |
| `csharp/exposed-pointer` | Medium | Public and protected fields of the type `IntPtr`, `nint` or a pointer that are not `readonly` |
| `csharp/handle-without-finalizer` | Low | Disposable classes that keep an `IntPtr` they got from native code, without a finalizer: when nobody calls `Dispose`, it leaks |
| `csharp/hidden-base-method` | Low | A private method with the signature of a public one of the base class, and a method whose parameters are more general: calls that meant the base method end up here |
| `csharp/reserved-enum-member` | Info | A name for later: giving it a meaning then breaks who used it |
| `csharp/nested-generic-parameter` | Info (off by default) | `ICollection<ICollection<int>>` in a public method: hard to make and to read |
| `csharp/uninferable-type-parameter` | Info (off by default) | Generic methods whose type parameter is in none of the parameters: `Get<User>()` |
| `csharp/enum-storage` | Info (off by default) | `enum Color : byte`: it saves nothing outside large arrays and native structures |
| `csharp/field-differs-by-case` | Medium | `protected int Count` in the base class and `count` in this one: easy to pick the wrong one |
| `csharp/exception-constructors` | Info (off by default) | Public exceptions without `(string message)` and `(string message, Exception innerException)` |
| `csharp/lowercase-normalization` | Info (off by default) | `ToLowerInvariant()` before a comparison: a few letters do not come back from lower case. Upper case, or a comparison that ignores case, is safe |
| `csharp/type-named-like-framework` | Info (off by default) | Public types called `Collections`, `Drawing`, `IO`, `Linq`, `Net`, `Text`, `Threading`, `Xml`… |
| `csharp/get-method-as-property` | Info (off by default) | Public `GetName()` methods that take nothing and only give back a field |
| `csharp/property-and-get-method` | Low | A type with both `Name` and `GetName()`: which one is the right one? |
| `csharp/flags-on-plain-enum` | Low | Members with values that are neither one bit nor a combination of the others |
| `csharp/public-native-method` | Low | Public `extern` methods: wrap them, so that arguments and errors are checked in one place |
| `csharp/prefer-datetimeoffset` | Info (off by default) | `DateTime.Now` and `new DateTime(…)`, where a `DateTimeOffset` says which moment is meant |
| `csharp/time-zone-converter` | Info | `TZConvert.GetTimeZoneInfo(…)`: `TimeZoneInfo.FindSystemTimeZoneById` knows both kinds of name since .NET 6 |
| `csharp/hardcoded-date-format` | Info (off by default) | `date.ToString("dd/MM/yyyy")`: the order of day and month depends on the reader. ISO formats are left out |
| `csharp/formattable-string` | Info | `FormattableString.Invariant($"…")`, where `string.Create(CultureInfo.InvariantCulture, $"…")` makes no array |
| `csharp/log-placeholder-naming` | Info (off by default) | `logger.LogInformation("{userId}", id)`: searches in the log are by name, so all should be written alike |
| `csharp/raw-request-data` | Info | `Request.Form["a"]`, `Request.Query["a"]` and `Request.Headers["a"]`, where a parameter is converted and checked |
| `csharp/route-only-on-actions` | Low | A template on `[HttpGet("…")]` in a controller without `[Route]`: its other actions follow the conventional routes |
| `csharp/undocumented-response` | Info (off by default) | API actions that return `IActionResult` with a value and have no `[ProducesResponseType]`: OpenAPI does not show the type |
| `csharp/forgiven-default` | Low | `items.FirstOrDefault()!`: `First()` fails here with a clear message, this fails later with a `NullReferenceException` |
| `csharp/several-collection-includes` | Low | Two `Include` calls for collections in a query without `AsSplitQuery`: the database sends every row of one for every row of the other |
| `csharp/narrowing-migration` | Medium | `AlterColumn` with a smaller `maxLength` than `oldMaxLength`, or a narrower number type: the migration fails, or cuts data that is there |
| `csharp/ignored-include` | Low | `Include` before `Select`, `GroupBy`, `Count`, `Any` or `Sum`: the result is not the entity, so nothing is loaded |
| `csharp/split-declaration` | Info | `int a; a = 1;`, where `int a = 1;` says it |
| `csharp/local-function-not-static` | Info (off by default) | Local functions that use nothing of the method around them: `static` says so, and keeps it so |
| `csharp/object-as-lock` | Info (off by default) | `private readonly object gate = new();` that is only locked on: `System.Threading.Lock` (.NET 9) is faster and cannot be used for anything else |
| `csharp/hash-of-mutable-field` | Low (off by default) | An object in a dictionary or `HashSet` cannot be found any more after the field changes |
| `csharp/generic-compared-with-null` | Low | `T value` where `T` can be a number: `value == null` is then never true |
| `csharp/missing-stathread` | Medium | `Main` with `Application.Run(…)` and without `[STAThread]`: the clipboard, dialogs and drag and drop then fail |
