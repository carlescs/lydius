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

    private static RuleDefinition Secret(string id, string name, Severity severity, string description) =>
        new(id, FindingKind.Secret, name, description, severity);
}
