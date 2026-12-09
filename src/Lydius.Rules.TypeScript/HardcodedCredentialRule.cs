using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// String literals used as credentials: assigned to a variable, property, class field or object key called password,
/// secret, apiKey, token…, and connection strings with a password. Whether a name and value make a credential is
/// decided by <see cref="CredentialHeuristics"/>, as for C#, after two exceptions of JavaScript's own: fetch's
/// credential modes (<c>credentials: 'include'</c>) and CSS selectors (<c>password: '[type=password]'</c>).
/// </summary>
[LydiusRule(
    TypeScriptAnalyzer.HardcodedCredentialRuleId,
    FindingKind.Sast,
    "Hardcoded credential",
    Severity.High,
    "String literals in password, secret or token variables, properties and object keys, and in connection strings.",
    HelpUri = "https://cwe.mitre.org/data/definitions/798.html",
    Group = "Authentication and sessions")]
public sealed class HardcodedCredentialRule : ITypeScriptRule
{
    /// <summary>The request modes of fetch's <c>credentials</c> and of <c>crossorigin</c>.</summary>
    private static readonly HashSet<string> RequestModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "include", "omit", "same-origin", "use-credentials", "anonymous",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var reported = new HashSet<TsNode>();
        foreach (var node in tree.Root.Descendants())
        {
            if (NamedValue(node) is var (name, value) && TsSyntaxTree.StringValue(value) is { } text && IsCredential(name, text))
            {
                reported.Add(TsSyntaxTree.Unwrap(value));
                yield return new TsRuleMatch(node, CredentialHeuristics.Message(name));
            }
        }

        foreach (var node in tree.Root.Descendants())
        {
            if (node.Kind is ("string" or "template_string") && !reported.Contains(node)
                && TsSyntaxTree.StringValue(node) is { } text && CredentialHeuristics.ConnectionStringPassword(text) is { } local)
            {
                yield return new TsRuleMatch(node, CredentialHeuristics.ConnectionStringMessage(local), local ? Severity.Low : null);
            }
        }
    }

    internal static bool IsCredential(string name, string value) =>
        !RequestModes.Contains(value) && !value.Contains('[', StringComparison.Ordinal) && CredentialHeuristics.IsCredential(name, value);

    /// <summary>The value <paramref name="node"/> gives something named: a variable, an assigned property, a class field or an object key.</summary>
    private static (string Name, TsNode Value)? NamedValue(TsNode node) => node.Kind switch
    {
        "variable_declarator" when node.Field("name") is { Kind: "identifier" } name && node.Field("value") is { } value => (name.Text, value),
        "assignment_expression" when Name(node.Field("left")) is { } name && node.Field("right") is { } value => (name, value),
        "public_field_definition" or "field_definition" when Name(node.Field("name") ?? node.Field("property")) is { } name && node.Field("value") is { } value
            => (name, value),
        "pair" when Name(node.Field("key")) is { } name && node.Field("value") is { } value => (name, value),
        _ => null,
    };

    private static string? Name(TsNode? node) => node?.Kind switch
    {
        "identifier" or "property_identifier" or "private_property_identifier" => node.Text.TrimStart('#'),
        "member_expression" => node.Field("property")?.Text.TrimStart('#'),
        "string" => TsSyntaxTree.StringValue(node),
        _ => null,
    };
}
