using System.Text.RegularExpressions;
using Lydius.Analyzers.Secrets;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Secrets;

/// <summary>Regex timeout for every secret pattern, so a pathological file cannot stall a scan.</summary>
internal static class Patterns
{
    public const int TimeoutMs = 2000;
}

[LydiusRule("secret/private-key", FindingKind.Secret, "Private key", Severity.Critical, "PEM private key blocks (RSA, EC, OpenSSH, PGP, ...).", Group = "Keys and credentials")]
public sealed partial class PrivateKeyRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["PRIVATE KEY"];

    public double MinEntropy => 4.0;

    [GeneratedRegex(@"-----BEGIN[ A-Z0-9]{0,30}PRIVATE KEY(?: BLOCK)?-----(?<secret>[\s\S]{40,16384}?)-----END[ A-Z0-9]{0,30}PRIVATE KEY(?: BLOCK)?-----", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/aws-access-key-id", FindingKind.Secret, "AWS access key ID", Severity.Critical, "AWS access key IDs (AKIA..., ASIA...).", Group = "Cloud providers")]
public sealed partial class AwsAccessKeyIdRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["AKIA", "ASIA", "ABIA", "ACCA"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>(?:AKIA|ASIA|ABIA|ACCA)[A-Z0-9]{16})\b", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/aws-secret-access-key", FindingKind.Secret, "AWS secret access key", Severity.Critical, "AWS secret access keys assigned to an aws_secret... variable.", Group = "Cloud providers")]
public sealed partial class AwsSecretAccessKeyRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["aws"];

    public double MinEntropy => 4.0;

    [GeneratedRegex(@"(?i)aws[a-z0-9_.-]{0,30}(?:secret|sk)[a-z0-9_.-]{0,30}[""']?\s*[:=]{1,2}\s*[""']?(?<secret>[A-Za-z0-9/+]{40})(?![A-Za-z0-9/+=])", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/github-token", FindingKind.Secret, "GitHub token", Severity.Critical, "GitHub personal access, OAuth, app and refresh tokens.", Group = "Source control and packages")]
public sealed partial class GitHubTokenRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>gh[pousr]_[A-Za-z0-9]{36,255}|github_pat_[A-Za-z0-9_]{82})\b", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/gitlab-token", FindingKind.Secret, "GitLab token", Severity.Critical, "GitLab personal access tokens.", Group = "Source control and packages")]
public sealed partial class GitLabTokenRule : ISecretRule
{
    public string Subject => "GitLab personal access token";

    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["glpat-"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>glpat-[A-Za-z0-9_-]{20,64})", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/stripe-secret-key", FindingKind.Secret, "Stripe secret key", Severity.Critical, "Stripe live secret and restricted keys.", Group = "Services")]
public sealed partial class StripeSecretKeyRule : ISecretRule
{
    public string Subject => "Stripe live secret key";

    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["_live_"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>(?:sk|rk)_live_[A-Za-z0-9]{20,247})\b", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/azure-storage-key", FindingKind.Secret, "Azure storage key", Severity.Critical, "Azure storage account keys in connection strings.", Group = "Cloud providers")]
public sealed partial class AzureStorageKeyRule : ISecretRule
{
    public string Subject => "Azure storage account key";

    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["AccountKey="];

    public double MinEntropy => 4.0;

    [GeneratedRegex(@"AccountKey=(?<secret>[A-Za-z0-9+/]{86}==)", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/slack-token", FindingKind.Secret, "Slack token", Severity.High, "Slack bot, user and app tokens.", Group = "Services")]
public sealed partial class SlackTokenRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["xox"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>xox[abposr]-[A-Za-z0-9-]{10,250})", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/slack-webhook", FindingKind.Secret, "Slack webhook URL", Severity.High, "Slack incoming webhook URLs.", Group = "Services")]
public sealed partial class SlackWebhookRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["hooks.slack.com"];

    [GeneratedRegex(@"(?<secret>https://hooks\.slack\.com/services/T[A-Z0-9]{6,}/B[A-Z0-9]{6,}/[A-Za-z0-9]{20,})", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/google-api-key", FindingKind.Secret, "Google API key", Severity.High, "Google API keys.", Group = "Cloud providers")]
public sealed partial class GoogleApiKeyRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["AIza"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>AIza[0-9A-Za-z_-]{35})(?![0-9A-Za-z_-])", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/npm-token", FindingKind.Secret, "npm token", Severity.High, "npm access tokens.", Group = "Source control and packages")]
public sealed partial class NpmTokenRule : ISecretRule
{
    public string Subject => "npm access token";

    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["npm_"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>npm_[A-Za-z0-9]{36})\b", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/jwt", FindingKind.Secret, "JSON Web Token", Severity.Medium, "Signed JSON Web Tokens.", Group = "Keys and credentials")]
public sealed partial class JwtRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["eyJ"];

    public double MinEntropy => 3.0;

    [GeneratedRegex(@"\b(?<secret>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{16,})", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/url-credentials", FindingKind.Secret, "Password in a URL", Severity.High, "Passwords written into URLs, before the host name.", Group = "Keys and credentials")]
public sealed partial class UrlCredentialsRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["://"];

    public double MinEntropy => 3.0;

    public bool IsGeneric => true;

    // Starts at "://" (any scheme) so the engine can skip ahead to it.
    [GeneratedRegex(@"://[^\s:/@""'<>]{1,64}:(?<secret>[^\s/@""'<>]{6,128})@[A-Za-z0-9.-]+", RegexOptions.None, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}

[LydiusRule("secret/generic", FindingKind.Secret, "Possible secret", Severity.High, "High-entropy values assigned to password, secret, token or key variables.", Group = "Keys and credentials")]
public sealed partial class GenericRule : ISecretRule
{
    public Regex Pattern => Regex();

    public IReadOnlyList<string> Keywords { get; } = ["password", "passwd", "pwd", "secret", "token", "key"];

    public double MinEntropy => 3.5;

    public bool IsGeneric => true;

    /// <summary>
    /// URLs, paths and variable references are configuration, and values without a digit are names or selectors
    /// ("LYDIUS_TOKEN", "[type=password]"), not random secrets.
    /// </summary>
    public bool IsNotSecret(string value) =>
        !value.Any(char.IsAsciiDigit)
        || value.Contains("://", StringComparison.Ordinal)
        || value.StartsWith('/') || value.StartsWith('$') || value.StartsWith('%')
        || value.StartsWith("./", StringComparison.Ordinal) || value.StartsWith("../", StringComparison.Ordinal)
        || value.StartsWith("~/", StringComparison.Ordinal);

    // Starts at the keyword so the engine can skip ahead to it; the analyzer extends the variable
    // name (group "key") backwards. The value: printable ASCII except quotes and backtick.
    [GeneratedRegex(@"(?<key>(?:password|passwd|pwd|secret|token|api[_.-]?key|access[_.-]?key|private[_.-]?key|client[_.-]?secret)[a-z0-9_.-]{0,40})[""']?\s*(?::=|=>|=|:)\s*(?<q>[""'`])(?<secret>[!#-&(-_a-~]{12,256})\k<q>", RegexOptions.IgnoreCase, Patterns.TimeoutMs)]
    private static partial Regex Regex();
}
