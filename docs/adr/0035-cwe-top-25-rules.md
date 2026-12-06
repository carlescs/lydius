# 0035 — CWE Top 25 C# rules

Status: accepted (extends ADR 0008)

## Context

The 2025 MITRE CWE Top 25 Most Dangerous Software Weaknesses ranks the most prevalent and severe root-cause weaknesses. Five entries were already covered by existing C# rules: SQL injection (CWE-89, `csharp/sql-injection`), OS and general command injection (CWE-78 and CWE-77, `csharp/command-injection`), null pointer dereference (CWE-476, `csharp/null-dereference`) and untrusted deserialization (CWE-502, `csharp/binary-formatter`).

Nine entries do not map to low-false-positive C# AST rules:
- Five target native C/C++ memory management that the .NET runtime prevents in safe code: CWE-787 (Out-of-bounds Write), CWE-416 (Use After Free), CWE-125 (Out-of-bounds Read), CWE-120 (Classic Buffer Overflow) and CWE-122 (Heap-based Buffer Overflow).
- Four depend on application-specific authorization and authentication domain rules that cannot be inferred from syntax without flooding legitimate public endpoints or multi-user queries with false positives: CWE-862 (Missing Authorization), CWE-863 (Incorrect Authorization), CWE-306 (Missing Authentication for Critical Function) and CWE-639 (Authorization Bypass Through User-Controlled Key / IDOR).

The remaining eleven entries have clear, low-noise C# and ASP.NET patterns.

## Decision

Add eleven rules, listed in `RuleCatalog` and `src/Lydius.Analyzers.CSharp/README.md`:

- `csharp/xss` (High, CWE-79): HTML assembled from unencoded runtime values and passed to `IHtmlHelper.Raw`, `HtmlString`, Blazor's `MarkupString`, `Results.Content` / `ControllerBase.Content` with `"text/html"` (or `"application/xhtml+xml"`), or `HttpResponse.WriteAsync` when the body contains HTML markup or sets `ContentType` to `text/html`. Passing an unbuilt non-constant variable directly to `Html.Raw`, `HtmlString` or `MarkupString` is **Medium** (the caller may hold sanitized markup). Values wrapped in `WebUtility.HtmlEncode`, `HttpUtility.HtmlEncode` or `HtmlEncoder.Encode`, and non-markup primitives (`int`, `bool`, `Guid`), are not reported.
- `csharp/csrf-disabled` (High, CWE-352): `[IgnoreAntiforgeryToken]` on MVC controllers, Razor `PageModel`s or state-changing actions. `[IgnoreAntiforgeryToken]` on `[ApiController]` types and `.DisableAntiforgery()` on non-GET Minimal API endpoints are **Medium**, since token-authenticated APIs and signed webhooks do not rely on cookies. `GET`/`HEAD`/`OPTIONS` endpoints are ignored.
- `csharp/path-traversal` (High, CWE-22): inside HTTP handlers (`WebEndpoint`), caller-supplied path inputs reaching `File.*`, `Directory.*`, `FileStream`, `StreamReader`/`StreamWriter`, `FileInfo`/`DirectoryInfo` or `PhysicalFile` without `Path.GetFileName` or a `Path.GetFullPath` + `StartsWith` boundary check; and, anywhere, `ZipArchiveEntry.FullName` extracted without a boundary check (Zip Slip). File operations outside HTTP handlers are left alone so CLI and build tools stay clean.
- `csharp/code-injection` (High, CWE-94): code or filter expressions built from runtime values (or passed directly from HTTP request inputs) to `CSharpScript.EvaluateAsync`/`RunAsync`/`Create`, `CodeDomProvider.CompileAssemblyFromSource`, `DataTable.Compute` or `DynamicExpressionParser.ParseLambda`.
- `csharp/unrestricted-file-upload` (High, CWE-434): saving an `IFormFile` or `HttpPostedFile` (`CopyTo`, `CopyToAsync`, `SaveAs`) in a callable that reads the client-supplied `FileName` without checking `Path.GetExtension` or `FileName.EndsWith` in a condition.
- `csharp/unbounded-stackalloc` (Medium, CWE-121): `stackalloc` inside a loop (which grows the stack frame on every iteration until the method returns), with a constant length over 8,192 elements, or with a runtime length not bounded by `Math.Min` / `int.Min`, a guarding `if`, `ThrowIfGreaterThan`, or a ternary such as `len <= 256 ? stackalloc byte[len] : new byte[len]`.
- `csharp/input-validation-disabled` (Medium, CWE-20): `ApiBehaviorOptions.SuppressModelStateInvalidFilter = true`, `MvcOptions.ModelValidatorProviders.Clear()`, `[ValidateInput(false)]` and `[AllowHtml]`.
- `csharp/permissive-cors` (High, CWE-284): `CorsPolicyBuilder.SetIsOriginAllowed` with a callback that always returns `true` (`TlsValidationRule.AcceptsAll`), `AllowAnyOrigin()` and `[EnableCors("*")]` — **High** when combined with `AllowCredentials` / `SupportsCredentials = true`, **Medium** without credentials.
- `csharp/sensitive-data-exposure` (Medium, CWE-200): `UseDeveloperExceptionPage()`, `DbContextOptionsBuilder.EnableSensitiveDataLogging()`, `HubOptions.EnableDetailedErrors = true` and `CircuitOptions.DetailedErrors = true` outside an `IsDevelopment()` / `IsEnvironment(…)` / `Debugger.IsAttached` check. Passing `false` or an expression such as `env.IsDevelopment()` to `EnableSensitiveDataLogging` is not reported.
- `csharp/ssrf` (High, CWE-918): inside HTTP handlers, outbound `HttpClient` or `HttpRequestMessage` requests whose URL or host comes from caller input without a `.Host`/`.Authority` allowlist check. Fixed-host URLs that interpolate or concatenate unescaped caller strings into the path or query are **Medium**; segments encoded with `Uri.EscapeDataString`/`UrlEncode` and numeric/`Guid` parameters are safe.
- `csharp/request-size-limit-disabled` (Medium, CWE-770): `[DisableRequestSizeLimit]`, `MaxRequestBodySize = null` (or `long.MaxValue`), `[RequestSizeLimit(long.MaxValue)]` and `FormOptions.MultipartBodyLengthLimit = long.MaxValue`.

## Consequences

- Lydius now ships 24 built-in C# SAST rules, covering all 16 C#/.NET-applicable entries of the 2025 CWE Top 25.
- Every rule checks exact containing types when Roslyn resolves symbols and falls back to type/member names in source-only mode, so user-defined classes with similar method names are ignored in restored builds while unrestored scans still work.
- `tests/fixtures/csharp/vulnerable-app` references the SDK's `Microsoft.AspNetCore.App` shared framework (still offline, with zero NuGet packages), exercising all eleven rules in both MSBuild-resolved and source-only fallback modes.
