using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Connection string literals that log in with an empty password (<c>Server=db;User Id=sa;Password=;</c>): the database
/// accepts anyone who knows the user name (CWE-521). Local servers (<c>localhost</c>, <c>127.0.0.1</c>, LocalDB), and
/// strings that use integrated security, are left out. Non-empty passwords are <c>csharp/hardcoded-credential</c>.
/// </summary>
[LydiusRule(
    "csharp/empty-database-password",
    FindingKind.Sast,
    "Empty database password",
    Severity.High,
    "Connection strings for a remote server that log in with an empty password.",
    HelpUri = "https://cwe.mitre.org/data/definitions/521.html",
    Group = "Authentication and sessions")]
public sealed partial class EmptyDatabasePasswordRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var literal in root.DescendantTokens().Where(t => t.IsKind(SyntaxKind.StringLiteralToken)))
        {
            ct.ThrowIfCancellationRequested();
            var text = literal.ValueText;
            var server = Server().Match(text);
            if (server.Success && EmptyPassword().IsMatch(text) && !IntegratedSecurity().IsMatch(text) && !IsLocal(server.Groups["host"].Value.Trim()))
            {
                yield return new RuleMatch(
                    literal.Parent!,
                    "This connection string logs in with an empty password, so anyone who knows the user name can use the database (CWE-521). Give the account a strong password and read the connection string from configuration or a secret store.");
            }
        }
    }

    private static bool IsLocal(string host)
    {
        host = host.ToLowerInvariant();
        if (host.StartsWith("tcp:", StringComparison.Ordinal))
        {
            host = host[4..];
        }

        host = host.Split(',', ':')[0];
        return host is "localhost" or "127.0.0.1" or "." or "(local)" or "::1" or "[::1]" or "" || host.StartsWith("(localdb)", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"(?:^|;)\s*(?:server|host|data source|datasource|address|addr)\s*=\s*(?<host>[^;]*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Server();

    [GeneratedRegex(@"(?:^|;)\s*(?:password|pwd)\s*=\s*(?:;|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EmptyPassword();

    [GeneratedRegex(@"(?:^|;)\s*(?:integrated security|trusted_connection)\s*=\s*(?:true|yes|sspi)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex IntegratedSecurity();
}
