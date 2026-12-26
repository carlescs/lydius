using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Requests and connections to http, ftp, telnet or ldap addresses, and gRPC without TLS.
/// </summary>
[LydiusRule(
    "go/cleartext-protocol",
    FindingKind.Sast,
    "Clear-text protocol",
    Severity.Medium,
    "Requests and connections to http, ftp, telnet or ldap addresses, and gRPC without TLS.",
    HelpUri = "https://cwe.mitre.org/data/definitions/319.html",
    Group = "Transport security",
    IsSecurityHotspot = true)]
public sealed partial class CleartextProtocolRule() : GoNodeRule("interpreted_string_literal", "raw_string_literal", "call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "call_expression")
        {
            return G.Calls(node, "google.golang.org/grpc.WithInsecure") ? At(node, "Everyone on the network can read and change this (CWE-319). Use grpc.WithTransportCredentials with credentials.NewTLS.") : null;
        }

        if (GoSyntaxTree.StringValue(node) is not { } text || Address().Match(text) is not { Success: true } match || !IsUsed(node))
        {
            return null;
        }

        var host = match.Groups[1].Value;
        return !host.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) && !host.StartsWith("127.", StringComparison.Ordinal) && !host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            && !host.Contains("example.", StringComparison.OrdinalIgnoreCase) && !host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase) && host.Contains('.', StringComparison.Ordinal)
            ? At(node, "Everyone on the network can read and change this (CWE-319). Use https, SFTP, SSH or ldaps.") : null;
    }

    private static readonly HashSet<string> Users = new(StringComparer.Ordinal)
    {
        "net/http.Get", "net/http.Head", "net/http.Post", "net/http.PostForm", "net/http.NewRequest", "net/http.NewRequestWithContext", "net/url.Parse", "github.com/go-ldap/ldap/v3.DialURL",
    };

    /// <summary>Whether something is asked for at the address; the same text is also a namespace or a link in a page.</summary>
    private static bool IsUsed(GoNode literal)
    {
        var argument = literal;
        while (argument.Parent is { Kind: "binary_expression" or "parenthesized_expression" } parent)
        {
            argument = parent;
        }

        return argument.Parent is { Kind: "argument_list" } arguments && G.Called(arguments.Parent) is { } called && Users.Contains(called);
    }

    [GeneratedRegex(@"^(?:http|ftp|telnet|ldap)://([^/:?#\s]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Address();
}
