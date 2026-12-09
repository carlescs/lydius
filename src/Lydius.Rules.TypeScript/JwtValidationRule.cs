using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSON Web Tokens accepted without a full check (CWE-347), with the <c>jsonwebtoken</c> package:
/// <list type="bullet">
/// <item><c>verify</c> allowing the <c>none</c> algorithm, or <c>sign</c> with it (High): such tokens carry no
/// signature, so anyone can write one;</item>
/// <item><c>verify</c> with <c>ignoreExpiration: true</c> (Medium): stolen tokens never expire;</item>
/// <item><c>decode</c> in a function that never calls <c>verify</c> (Medium): <c>decode</c> reads the claims without
/// checking the signature.</item>
/// </list>
/// </summary>
[LydiusRule(
    "typescript/jwt-validation-disabled",
    FindingKind.Sast,
    "JWT validation disabled",
    Severity.High,
    "jsonwebtoken verify or sign with the none algorithm, verify with ignoreExpiration (Medium), and decode without verify (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/347.html",
    Group = "Authentication and sessions")]
public sealed class JwtValidationRule : ITypeScriptRule
{
    private const string Module = "jsonwebtoken";

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var calls = tree.Root.Descendants("call_expression")
            .Select(c => (Call: c, Name: c.Field("function") is { } f && tree.Resolve(f) is { Module: Module } target ? target.Name : null))
            .Where(c => c.Name is "verify" or "sign" or "decode")
            .ToList();
        foreach (var (call, name) in calls)
        {
            ct.ThrowIfCancellationRequested();
            var options = StringFlow.Arguments(call).Skip(name == "decode" ? 1 : 2).Select(TsSyntaxTree.Unwrap).FirstOrDefault(a => a.Kind == "object");
            switch (name)
            {
                case "verify" when options is not null && Property(options, "algorithms") is { Kind: "array" } algorithms
                    && algorithms.NamedChildren.Any(IsNone):
                    yield return new TsRuleMatch(call, "verify accepts the 'none' algorithm, so a token without a signature passes and anyone can write one (CWE-347). List only the algorithms you sign with, e.g. algorithms: ['RS256'].");
                    break;
                case "sign" when options is not null && Property(options, "algorithm") is { } algorithm && IsNone(algorithm):
                    yield return new TsRuleMatch(call, "sign with the 'none' algorithm creates tokens without a signature, which anyone can forge (CWE-347). Sign with HS256, RS256 or ES256.");
                    break;
                case "verify" when options is not null && Property(options, "ignoreExpiration") is { Kind: "true" }:
                    yield return new TsRuleMatch(call, "verify with ignoreExpiration: true accepts expired tokens, so a stolen token works forever (CWE-613). Remove the option, and allow clock skew with clockTolerance instead.", Severity.Medium);
                    break;
                case "decode" when !CallsVerify(call, calls):
                    yield return new TsRuleMatch(call, "decode reads the token's claims without checking its signature, so anyone can forge them (CWE-347). Use verify, or verify the token before trusting what decode returns.", Severity.Medium);
                    break;
            }
        }
    }

    private static bool IsNone(TsNode value) => string.Equals(TsSyntaxTree.StringValue(value), "none", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the function around a <c>decode</c> (or the file, at the top level) also verifies a token.</summary>
    private static bool CallsVerify(TsNode decode, List<(TsNode Call, string? Name)> calls)
    {
        var scope = Calls.EnclosingFunction(decode);
        return calls.Any(c => c.Name == "verify" && (scope is null || c.Call.Ancestors().Contains(scope)));
    }

    private static TsNode? Property(TsNode options, string name) => options.NamedChildren
        .Where(p => p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) == name)
        .Select(p => p.Field("value") is { } v ? TsSyntaxTree.Unwrap(v) : null).FirstOrDefault();
}
