using Lydius.Core.Findings;

namespace Lydius.Core.Rules;

/// <summary>A rule that can be turned off for a project.</summary>
/// <param name="Id">The rule id findings carry; for dependency advisories, <see cref="RuleCatalog.VulnerableDependencyId"/>.</param>
/// <param name="Name">Short title, for the dashboard.</param>
/// <param name="Description">What it finds.</param>
/// <param name="Severity">Default severity; null when each finding has its own (advisories).</param>
/// <param name="HelpUri">Background, usually the CWE entry.</param>
public sealed record RuleDefinition(
    string Id,
    FindingKind Kind,
    string Name,
    string Description,
    Severity? Severity,
    Uri? HelpUri = null);

/// <summary>
/// The built-in rules, as listed by the server (which does not load the analyzers). The analyzers' tests
/// check that every rule they run is listed here with the same id and severity.
/// </summary>
public static class RuleCatalog
{
    /// <summary>Stands for every dependency advisory: SCA findings carry the advisory id as their rule id.</summary>
    public const string VulnerableDependencyId = "sca/vulnerable-dependency";

    public static IReadOnlyList<RuleDefinition> All { get; } =
    [
        new(VulnerableDependencyId, FindingKind.Sca, "Vulnerable dependency",
            "NuGet and npm packages in lockfiles with a known OSV advisory. Each finding takes the advisory's id and severity.", null,
            new("https://osv.dev/")),

        new("csharp/sql-injection", FindingKind.Sast, "SQL injection",
            "SQL built by concatenation, interpolation, string.Format or StringBuilder and passed to ADO.NET, EF Core raw SQL or Dapper.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/89.html")),
        new("csharp/hardcoded-credential", FindingKind.Sast, "Hardcoded credential",
            "String literals in password, secret or token variables, credential parameters and connection strings.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/798.html")),
        new("csharp/weak-hash", FindingKind.Sast, "Weak hash algorithm",
            "MD5 and SHA-1, which are broken for security purposes.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/328.html")),
        new("csharp/binary-formatter", FindingKind.Sast, "Insecure deserialization",
            "Deserialize on BinaryFormatter and other IFormatter implementations.",
            Severity.Critical, new("https://cwe.mitre.org/data/definitions/502.html")),
        new("csharp/tls-validation-disabled", FindingKind.Sast, "TLS validation disabled",
            "Certificate validation callbacks that always return true.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/295.html")),
        new("csharp/command-injection", FindingKind.Sast, "Command injection",
            "Process file names and argument strings built from runtime values and passed to Process.Start or ProcessStartInfo (Medium for arguments of a program that is not a shell).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/78.html")),
        new("csharp/weak-cipher", FindingKind.Sast, "Weak cipher",
            "DES and RC2, Triple DES (Medium) and the ECB mode (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/327.html")),
        new("csharp/xxe", FindingKind.Sast, "XML external entities",
            "XML parsers given an XmlUrlResolver, and DTD processing turned on (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/611.html")),
        new("csharp/insecure-random", FindingKind.Sast, "Insecure randomness",
            "System.Random used to make tokens, passwords, keys, salts or codes.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/338.html")),
        new("csharp/jwt-validation-disabled", FindingKind.Sast, "JWT validation disabled",
            "TokenValidationParameters that accept unsigned tokens or skip the signature, or expired tokens (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/347.html")),
        new("csharp/regex-dos", FindingKind.Sast, "Regular expression denial of service",
            "Regexes without a match timeout whose pattern is built from runtime values (not escaped) or nests quantifiers, such as (a+)+.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/1333.html")),
        new("csharp/null-dereference", FindingKind.Sast, "Possible null dereference",
            "Locals, parameters and call results that may be null where they are dereferenced, found by the compiler's nullable analysis.",
            Severity.Low, new("https://cwe.mitre.org/data/definitions/476.html")),
        new("csharp/async-void", FindingKind.Sast, "Async void",
            "Async methods, local functions and lambdas returning void (excluding event handlers), whose unhandled exceptions cannot be caught by callers and crash the process.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/248.html")),
        new("csharp/xss", FindingKind.Sast, "Cross-site scripting",
            "HTML built from unencoded runtime values in Html.Raw, HtmlString, MarkupString, Content(..., \"text/html\") or Response.WriteAsync, and unencoded variables rendered raw (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/79.html")),
        new("csharp/csrf-disabled", FindingKind.Sast, "CSRF validation disabled",
            "[IgnoreAntiforgeryToken] on MVC controllers, Razor pages or state-changing actions (Medium on [ApiController]), and DisableAntiforgery() on non-GET endpoints (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/352.html")),
        new("csharp/path-traversal", FindingKind.Sast, "Path traversal",
            "Request inputs reaching File, Directory, FileStream or PhysicalFile without Path.GetFileName or a GetFullPath + StartsWith check, and ZipArchiveEntry.FullName extracted without a boundary check.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/22.html")),
        new("csharp/code-injection", FindingKind.Sast, "Code injection",
            "Dynamic code or filter expressions built from runtime values or request inputs and passed to CSharpScript, CodeDomProvider, DataTable.Compute or DynamicExpressionParser.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/94.html")),
        new("csharp/unrestricted-file-upload", FindingKind.Sast, "Unrestricted file upload",
            "Uploaded IFormFile or HttpPostedFile saved using its client-supplied FileName without checking the file extension against an allowlist.",
            Severity.High, new("https://cwe.mitre.org/data/definitions/434.html")),
        new("csharp/unbounded-stackalloc", FindingKind.Sast, "Unbounded stackalloc",
            "stackalloc inside a loop, over 8,192 elements, or with an unbounded runtime length, risking an uncatchable StackOverflowException.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/121.html")),
        new("csharp/input-validation-disabled", FindingKind.Sast, "Input validation disabled",
            "SuppressModelStateInvalidFilter = true, ModelValidatorProviders.Clear(), [ValidateInput(false)] and [AllowHtml].",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/20.html")),
        new("csharp/permissive-cors", FindingKind.Sast, "Permissive CORS policy",
            "CorsPolicyBuilder.SetIsOriginAllowed accepting all origins, and AllowAnyOrigin() or [EnableCors(\"*\")] (High with credentials, Medium without).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/284.html")),
        new("csharp/sensitive-data-exposure", FindingKind.Sast, "Sensitive data exposure",
            "UseDeveloperExceptionPage(), EnableSensitiveDataLogging(), HubOptions.EnableDetailedErrors and CircuitOptions.DetailedErrors turned on outside a development environment check.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/200.html")),
        new("csharp/ssrf", FindingKind.Sast, "Server-side request forgery",
            "Outbound HttpClient or HttpRequestMessage calls in HTTP handlers whose URL or host comes from caller input without a host allowlist check, or with unescaped path/query segments (Medium).",
            Severity.High, new("https://cwe.mitre.org/data/definitions/918.html")),
        new("csharp/request-size-limit-disabled", FindingKind.Sast, "Request size limit disabled",
            "[DisableRequestSizeLimit], MaxRequestBodySize = null, [RequestSizeLimit(long.MaxValue)] and unbounded FormOptions.MultipartBodyLengthLimit.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/770.html")),
        new("csharp/insecure-temp-file", FindingKind.Sast, "Insecure temporary file",
            "Path.GetTempFileName(), which makes predictable names in a shared folder and leaves the file behind. Use Path.GetRandomFileName() in a private directory.",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/377.html")),
        new("csharp/cyclomatic-complexity", FindingKind.Sast, "Cyclomatic complexity",
            "Methods, constructors and operators whose cyclomatic complexity is above the project's maximum (15 unless the project sets another).",
            Severity.Low, new("https://en.wikipedia.org/wiki/Cyclomatic_complexity")),
        new("csharp/nested-ternary", FindingKind.Sast, "Nested ternary",
            "Conditional (?:) expressions nested inside another conditional expression, including chained ternaries.",
            Severity.Low, new("https://en.wikipedia.org/wiki/Ternary_conditional_operator")),
        new("csharp/sync-over-async", FindingKind.Sast, "Blocking on async code",
            "Task.Result, Wait(), GetAwaiter().GetResult(), Task.WaitAll/WaitAny on unfinished tasks, and Thread.Sleep in async functions (Low outside async functions).",
            Severity.Medium, new("https://cwe.mitre.org/data/definitions/833.html")),
        new("csharp/unobserved-task", FindingKind.Sast, "Unobserved task",
            "Calls returning a Task or ValueTask used as a statement, neither awaited nor kept, so their exceptions are lost.",
            Severity.Low, new("https://cwe.mitre.org/data/definitions/391.html")),
        new("csharp/undisposed-local", FindingKind.Sast, "Undisposed object",
            "Disposable objects a method creates and never disposes: locals without using that are not returned or passed on, and objects used once and dropped.",
            Severity.Low, new("https://cwe.mitre.org/data/definitions/772.html")),
        new("csharp/undisposed-field", FindingKind.Sast, "Undisposed field",
            "Disposable fields a class creates itself that nothing disposes, because the class is not IDisposable or its Dispose leaves them out.",
            Severity.Low, new("https://cwe.mitre.org/data/definitions/404.html")),

        Secret("secret/private-key", "Private key", Severity.Critical, "PEM private key blocks (RSA, EC, OpenSSH, PGP, ...)."),
        Secret("secret/aws-access-key-id", "AWS access key ID", Severity.Critical, "AWS access key IDs (AKIA..., ASIA...)."),
        Secret("secret/aws-secret-access-key", "AWS secret access key", Severity.Critical, "AWS secret access keys assigned to an aws_secret... variable."),
        Secret("secret/github-token", "GitHub token", Severity.Critical, "GitHub personal access, OAuth, app and refresh tokens."),
        Secret("secret/gitlab-token", "GitLab token", Severity.Critical, "GitLab personal access tokens."),
        Secret("secret/stripe-secret-key", "Stripe secret key", Severity.Critical, "Stripe live secret and restricted keys."),
        Secret("secret/azure-storage-key", "Azure storage key", Severity.Critical, "Azure storage account keys in connection strings."),
        Secret("secret/slack-token", "Slack token", Severity.High, "Slack bot, user and app tokens."),
        Secret("secret/slack-webhook", "Slack webhook URL", Severity.High, "Slack incoming webhook URLs."),
        Secret("secret/google-api-key", "Google API key", Severity.High, "Google API keys."),
        Secret("secret/npm-token", "npm token", Severity.High, "npm access tokens."),
        Secret("secret/jwt", "JSON Web Token", Severity.Medium, "Signed JSON Web Tokens."),
        Secret("secret/url-credentials", "Password in a URL", Severity.High, "Passwords written into URLs, before the host name."),
        Secret("secret/generic", "Possible secret", Severity.High, "High-entropy values assigned to password, secret, token or key variables."),
    ];

    private static readonly Dictionary<string, RuleDefinition> ById = All.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static RuleDefinition? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>The catalog id that turns a finding on or off: its rule id, or <see cref="VulnerableDependencyId"/> for advisories.</summary>
    public static string CatalogIdFor(FindingKind kind, string ruleId) => kind == FindingKind.Sca ? VulnerableDependencyId : ruleId;

    /// <summary>Whether a finding's rule is on, given the ids a project turned off. Rules missing from the catalog are always on.</summary>
    public static bool IsEnabled(FindingKind kind, string ruleId, IReadOnlyCollection<string> disabled) =>
        disabled.Count == 0 || !disabled.Contains(CatalogIdFor(kind, ruleId));

    /// <summary>The built-in documentation URL for a finding's rule, or null when none is defined.</summary>
    public static string? DefaultHelpUri(FindingKind kind, string ruleId) => kind switch
    {
        FindingKind.Sca => $"https://osv.dev/vulnerability/{Uri.EscapeDataString(ruleId)}",
        _ => Find(ruleId)?.HelpUri?.AbsoluteUri,
    };

    private static RuleDefinition Secret(string id, string name, Severity severity, string description) =>
        new(id, FindingKind.Secret, name, description, severity);
}
