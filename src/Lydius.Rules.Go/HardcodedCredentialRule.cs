using Lydius.Analyzers.Go;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// String literals used as credentials: in a variable, constant, field or map entry called password, secret, apiKey,
/// token…, as the password of SetBasicAuth and url.UserPassword, as the key of a JWT, an HMAC or AES, and connection
/// strings with a password. CredentialHeuristics decides whether a name and value make a credential, as for the other
/// languages; names of settings and headers (db.password) are left out.
/// </summary>
[LydiusRule(
    GoAnalyzer.HardcodedCredentialRuleId,
    FindingKind.Sast,
    "Hardcoded credential",
    Severity.High,
    "String literals in password, secret or token variables, fields and constants, as the password of SetBasicAuth, as the key of a JWT or an HMAC, and in connection strings.",
    HelpUri = "https://cwe.mitre.org/data/definitions/798.html",
    Group = "Authentication and sessions")]
public sealed class HardcodedCredentialRule : IGoRule
{
    public bool IncludesTests => false;

    public IEnumerable<GoRuleMatch> Analyze(GoSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var named = NamedCredentials(tree, ct).ToList();
        var reported = named.Select(c => G.Unwrap(c.Value)).ToHashSet();
        return named.Select(c => c.Match).Concat(ConnectionStrings(tree, reported));
    }

    private static IEnumerable<(GoNode Value, GoRuleMatch Match)> NamedCredentials(GoSyntaxTree tree, CancellationToken ct)
    {
        foreach (var node in tree.Nodes("var_spec", "const_spec", "short_var_declaration", "assignment_statement", "keyed_element", "call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            foreach (var (name, value) in NamedValues(node).Where(v => Literal(v.Value) is { } text && IsCredential(v.Name, text)))
            {
                yield return (value, new GoRuleMatch(node.Kind == "call_expression" ? node : value.Parent ?? value, CredentialHeuristics.Message(name ?? "key")));
            }
        }
    }

    private static bool IsCredential(string? name, string text) => name is null
        ? CredentialHeuristics.IsCredentialValue(text)
        : CredentialHeuristics.IsCredential(name, text) && !IsKeyName(text) && !text.Equals(name, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<GoRuleMatch> ConnectionStrings(GoSyntaxTree tree, HashSet<GoNode> reported)
    {
        foreach (var literal in tree.Nodes("interpreted_string_literal", "raw_string_literal"))
        {
            if (!reported.Contains(literal) && !IsPattern(literal) && GoSyntaxTree.StringValue(literal) is { } text && CredentialHeuristics.ConnectionStringPassword(text) is { } local)
            {
                yield return new GoRuleMatch(literal, CredentialHeuristics.ConnectionStringMessage(local), local ? Severity.Low : null);
            }
        }
    }

    private static readonly HashSet<string> CredentialWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "passwd", "pwd", "passphrase", "credential", "credentials", "secret", "token", "key", "apikey",
    };

    /// <summary>A setting's, header's or flag's name (<c>db.password</c>, <c>X-Auth-Token</c>), or a flag.</summary>
    internal static bool IsKeyName(string value)
    {
        if (value is "true" or "false")
        {
            return true;
        }

        var parts = value.Split(['.', '-', '_', ':'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or ':') && parts.Any(CredentialWords.Contains);
    }

    private static bool IsPattern(GoNode literal) => literal.Parent is { Kind: "argument_list" } arguments && G.Called(arguments.Parent)?.StartsWith("regexp.", StringComparison.Ordinal) == true;

    /// <summary>A literal itself, or in <c>[]byte("…")</c>. A constant's name is reported where the constant is.</summary>
    private static string? Literal(GoNode value) => GoSyntaxTree.StringValue(G.Unwrap(value));

    /// <summary>The values that a node gives something named; a null name for one that is always a credential.</summary>
    private static IEnumerable<(string? Name, GoNode Value)> NamedValues(GoNode node)
    {
        switch (node.Kind)
        {
            case "var_spec" or "const_spec":
                return node.Fields("name").Where(n => n.Kind == "identifier").Zip(G.Items(node.Field("value")), (n, v) => ((string?)n.Text, v));

            case "short_var_declaration" or "assignment_statement":
                return G.Items(node.Field("left")).Zip(G.Items(node.Field("right")), (n, v) => (Name: AssignedName(n), Value: v)).Where(p => p.Name is not null);

            case "keyed_element" when node.NamedChildren.ToList() is [{ } key, { } value] && value.NamedChildren.FirstOrDefault() is { } inner:
                return [(GoSyntaxTree.StringValue(key.NamedChildren.FirstOrDefault()) ?? key.Text, inner)];

            case "call_expression":
                return KeyOf(node) is { } secret ? [(null, secret)] : [];

            default:
                return [];
        }
    }

    private static string? AssignedName(GoNode target) => target.Kind switch
    {
        "identifier" => target.Text,
        "selector_expression" => target.Field("field")?.Text,
        _ => null,
    };

    /// <summary>The argument that is a password or key whatever its name.</summary>
    private static GoNode? KeyOf(GoNode call) => G.Name(call) switch
    {
        "SetBasicAuth" when G.Args(call) is [_, { } password] => password,
        "UserPassword" when G.Calls(call, "net/url.UserPassword") => G.Arg(call, 1),
        "SignedString" when G.Args(call) is [{ } key] => key,
        "New" when G.Calls(call, "crypto/hmac.New") => G.Arg(call, 1),
        "NewCipher" when G.Calls(call, "crypto/aes.NewCipher") => G.Arg(call, 0),
        _ => null,
    };
}
