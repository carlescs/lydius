using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// TLS certificate validation turned off: <c>rejectUnauthorized: false</c> (Node's https and tls, axios and most
/// clients), <c>strictSSL: false</c> (request), <c>checkServerIdentity</c> replaced by a function that accepts any
/// host, and <c>NODE_TLS_REJECT_UNAUTHORIZED = '0'</c>, which turns it off for the whole process.
/// </summary>
[LydiusRule(
    "typescript/tls-validation-disabled",
    FindingKind.Sast,
    "TLS certificate validation disabled",
    Severity.High,
    "rejectUnauthorized: false, strictSSL: false, a checkServerIdentity that accepts any host, or NODE_TLS_REJECT_UNAUTHORIZED = '0'.",
    HelpUri = "https://cwe.mitre.org/data/definitions/295.html",
    Group = "Cryptography")]
public sealed class TlsValidationDisabledRule : ITypeScriptRule
{
    private const string Fix = "anyone on the network path can read and change the traffic (CWE-295). Keep validation on, and trust a private CA with the ca option instead.";

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            var message = node.Kind switch
            {
                "pair" => Option(node),
                "assignment_expression" => Environment(node),
                _ => null,
            };
            if (message is not null)
            {
                yield return new TsRuleMatch(node, message);
            }
        }
    }

    private static string? Option(TsNode pair)
    {
        if (pair.Field("key") is not { } key || pair.Field("value") is not { } value)
        {
            return null;
        }

        value = TsSyntaxTree.Unwrap(value);
        return Calls.Name(key) switch
        {
            "rejectUnauthorized" or "strictSSL" when value.Kind == "false" || value.Text == "0" =>
                $"{Calls.Name(key)}: false accepts any certificate: {Fix}",
            "checkServerIdentity" when AcceptsAnyHost(value) =>
                $"checkServerIdentity accepts any host name: {Fix}",
            _ => null,
        };
    }

    /// <summary><c>() => undefined</c>, <c>() => {}</c>, <c>() => null</c>: a check that never returns an error.</summary>
    private static bool AcceptsAnyHost(TsNode function) =>
        Calls.IsFunction(function) && function.Field("body") is { } body
            && (body.Kind is "undefined" or "null" || body.Kind == "statement_block" && !body.NamedChildren.Any(c => c.Kind != "comment")
                || body.Kind == "statement_block" && body.NamedChildren.Where(c => c.Kind != "comment").ToList() is [{ Kind: "return_statement" } ret]
                    && ret.NamedChildren.FirstOrDefault() is null or { Kind: "undefined" or "null" });

    private static string? Environment(TsNode assignment) =>
        assignment.Field("left") is { } left
            && left.Text.Replace(" ", string.Empty, StringComparison.Ordinal) is "process.env.NODE_TLS_REJECT_UNAUTHORIZED" or "process.env['NODE_TLS_REJECT_UNAUTHORIZED']" or "process.env[\"NODE_TLS_REJECT_UNAUTHORIZED\"]"
            && assignment.Field("right") is { } right && (TsSyntaxTree.StringValue(right) == "0" || TsSyntaxTree.Unwrap(right).Text == "0")
            ? $"NODE_TLS_REJECT_UNAUTHORIZED = '0' turns certificate validation off for every TLS connection of the process: {Fix}"
            : null;
}
