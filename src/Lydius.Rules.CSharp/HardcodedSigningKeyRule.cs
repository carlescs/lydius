using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Keys for signing tokens or messages fixed in the source (CWE-321): <c>new SymmetricSecurityKey(Encoding.UTF8.GetBytes("…"))</c>
/// and <c>new HMACSHA256(…)</c> (any <c>HMAC</c> type) or <c>HMACSHA256.HashData(key, …)</c> with a constant key. Anyone with
/// the source or the binary can sign their own JWTs or messages. Read the key from configuration or a secret store.
/// </summary>
[LydiusRule(
    "csharp/hardcoded-signing-key",
    FindingKind.Sast,
    "Hard-coded signing key",
    Severity.High,
    "SymmetricSecurityKey and HMAC keys fixed in the source.",
    HelpUri = "https://cwe.mitre.org/data/definitions/321.html",
    Group = "Authentication and sessions")]
public sealed class HardcodedSigningKeyRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var key = node switch
            {
                BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var first, ..] } creation when IsKeyType(model.GetTypeInfo(creation, ct).Type, creation) => first,
                InvocationExpressionSyntax { ArgumentList.Arguments: [var first, _, ..] } invocation
                    when Expressions.NameOf(invocation.Expression) is "HashData" or "TryHashData"
                        && model.GetSymbolInfo(invocation, ct).Symbol is IMethodSymbol { Parameters: [{ Name: "key" }, ..] } method
                        && IsKeyType(method.ContainingType, null) => first,
                _ => null,
            };
            if (key is not null && ConstantBytes.Is(key.Expression, model, ct))
            {
                yield return new RuleMatch(
                    key,
                    "This signing key is fixed in the source, so anyone with the code or the binary can sign their own tokens or messages (CWE-321). Load the key from configuration or a secret store, and rotate the one that was committed.");
            }
        }
    }

    private static bool IsKeyType(ITypeSymbol? type, BaseObjectCreationExpressionSyntax? creation)
    {
        List<TypeRef> types = [];
        if (type is { TypeKind: not TypeKind.Error })
        {
            types.AddRange(TypeRef.SelfAndBases(type));
        }
        else if (creation is ObjectCreationExpressionSyntax { Type: var written } && TypeRef.FromSyntax(written) is { } byName)
        {
            types.Add(byName);
        }

        return types.Any(t => t.Is("Microsoft.IdentityModel.Tokens.SymmetricSecurityKey") || t.Is("System.Security.Cryptography.HMAC")
            || t.Name.StartsWith("HMACSHA", StringComparison.Ordinal) && !t.IsResolved);
    }
}
