using System.Text.RegularExpressions;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Secrets;

/// <summary>Built-in rules. Specific formats first; generic ones last (see <see cref="SecretRule.IsGeneric"/>).</summary>
public static partial class SecretRules
{
    private const int TimeoutMs = 2000;

    public static IReadOnlyList<SecretRule> All { get; } =
    [
        new("secret/private-key", "Private key", Severity.Critical, PrivateKey(), ["PRIVATE KEY"], MinEntropy: 4.0),
        new("secret/aws-access-key-id", "AWS access key ID", Severity.Critical, AwsAccessKeyId(), ["AKIA", "ASIA", "ABIA", "ACCA"], MinEntropy: 3.0),
        new("secret/aws-secret-access-key", "AWS secret access key", Severity.Critical, AwsSecretAccessKey(), ["aws"], MinEntropy: 4.0),
        new("secret/github-token", "GitHub token", Severity.Critical, GitHubToken(), ["ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_"], MinEntropy: 3.0),
        new("secret/gitlab-token", "GitLab personal access token", Severity.Critical, GitLabToken(), ["glpat-"], MinEntropy: 3.0),
        new("secret/stripe-secret-key", "Stripe live secret key", Severity.Critical, StripeSecretKey(), ["_live_"], MinEntropy: 3.0),
        new("secret/azure-storage-key", "Azure storage account key", Severity.Critical, AzureStorageKey(), ["AccountKey="], MinEntropy: 4.0),
        new("secret/slack-token", "Slack token", Severity.High, SlackToken(), ["xox"], MinEntropy: 3.0),
        new("secret/slack-webhook", "Slack webhook URL", Severity.High, SlackWebhook(), ["hooks.slack.com"]),
        new("secret/google-api-key", "Google API key", Severity.High, GoogleApiKey(), ["AIza"], MinEntropy: 3.0),
        new("secret/npm-token", "npm access token", Severity.High, NpmToken(), ["npm_"], MinEntropy: 3.0),
        new("secret/jwt", "JSON Web Token", Severity.Medium, Jwt(), ["eyJ"], MinEntropy: 3.0),
        new("secret/url-credentials", "Password in a URL", Severity.High, UrlCredentials(), ["://"], MinEntropy: 3.0, IsGeneric: true),
        new("secret/generic", "Possible secret", Severity.High, Generic(), ["password", "passwd", "pwd", "secret", "token", "key"], MinEntropy: 3.5, IsGeneric: true),
    ];

    [GeneratedRegex(@"-----BEGIN[ A-Z0-9]{0,30}PRIVATE KEY(?: BLOCK)?-----(?<secret>[\s\S]{40,16384}?)-----END[ A-Z0-9]{0,30}PRIVATE KEY(?: BLOCK)?-----", RegexOptions.None, TimeoutMs)]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(?<secret>(?:AKIA|ASIA|ABIA|ACCA)[A-Z0-9]{16})\b", RegexOptions.None, TimeoutMs)]
    private static partial Regex AwsAccessKeyId();

    [GeneratedRegex(@"(?i)aws[a-z0-9_.-]{0,30}(?:secret|sk)[a-z0-9_.-]{0,30}[""']?\s*[:=]{1,2}\s*[""']?(?<secret>[A-Za-z0-9/+]{40})(?![A-Za-z0-9/+=])", RegexOptions.None, TimeoutMs)]
    private static partial Regex AwsSecretAccessKey();

    [GeneratedRegex(@"\b(?<secret>gh[pousr]_[A-Za-z0-9]{36,255}|github_pat_[A-Za-z0-9_]{82})\b", RegexOptions.None, TimeoutMs)]
    private static partial Regex GitHubToken();

    [GeneratedRegex(@"\b(?<secret>glpat-[A-Za-z0-9_-]{20,64})", RegexOptions.None, TimeoutMs)]
    private static partial Regex GitLabToken();

    [GeneratedRegex(@"\b(?<secret>(?:sk|rk)_live_[A-Za-z0-9]{20,247})\b", RegexOptions.None, TimeoutMs)]
    private static partial Regex StripeSecretKey();

    [GeneratedRegex(@"AccountKey=(?<secret>[A-Za-z0-9+/]{86}==)", RegexOptions.None, TimeoutMs)]
    private static partial Regex AzureStorageKey();

    [GeneratedRegex(@"\b(?<secret>xox[abposr]-[A-Za-z0-9-]{10,250})", RegexOptions.None, TimeoutMs)]
    private static partial Regex SlackToken();

    [GeneratedRegex(@"(?<secret>https://hooks\.slack\.com/services/T[A-Z0-9]{6,}/B[A-Z0-9]{6,}/[A-Za-z0-9]{20,})", RegexOptions.None, TimeoutMs)]
    private static partial Regex SlackWebhook();

    [GeneratedRegex(@"\b(?<secret>AIza[0-9A-Za-z_-]{35})(?![0-9A-Za-z_-])", RegexOptions.None, TimeoutMs)]
    private static partial Regex GoogleApiKey();

    [GeneratedRegex(@"\b(?<secret>npm_[A-Za-z0-9]{36})\b", RegexOptions.None, TimeoutMs)]
    private static partial Regex NpmToken();

    [GeneratedRegex(@"\b(?<secret>eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{16,})", RegexOptions.None, TimeoutMs)]
    private static partial Regex Jwt();

    // Starts at "://" (any scheme) so the engine can skip ahead to it.
    [GeneratedRegex(@"://[^\s:/@""'<>]{1,64}:(?<secret>[^\s/@""'<>]{6,128})@[A-Za-z0-9.-]+", RegexOptions.None, TimeoutMs)]
    private static partial Regex UrlCredentials();

    // Starts at the keyword so the engine can skip ahead to it; the analyzer extends the variable
    // name (group "key") backwards. The value: printable ASCII except quotes and backtick.
    [GeneratedRegex(@"(?<key>(?:password|passwd|pwd|secret|token|api[_.-]?key|access[_.-]?key|private[_.-]?key|client[_.-]?secret)[a-z0-9_.-]{0,40})[""']?\s*(?::=|=>|=|:)\s*(?<q>[""'`])(?<secret>[!#-&(-_a-~]{12,256})\k<q>", RegexOptions.IgnoreCase, TimeoutMs)]
    private static partial Regex Generic();
}
