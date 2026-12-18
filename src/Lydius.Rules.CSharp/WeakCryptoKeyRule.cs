using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// RSA and DSA keys shorter than 2048 bits (CWE-326): <c>RSA.Create(1024)</c>, <c>new RSACryptoServiceProvider(1024)</c>,
/// <c>new DSACryptoServiceProvider(1024)</c>, <c>DSA.Create(1024)</c> and <c>KeySize = 1024</c> on an RSA or DSA object.
/// Keys of that size can be factored with enough computing power; NIST disallows them since 2013.
/// </summary>
[LydiusRule(
    "csharp/weak-crypto-key",
    FindingKind.Sast,
    "Weak cryptographic key",
    Severity.High,
    "RSA and DSA keys shorter than 2048 bits.",
    HelpUri = "https://cwe.mitre.org/data/definitions/326.html",
    Group = "Cryptography")]
public sealed class WeakCryptoKeyRule : ICSharpRule
{
    private const int MinimumBits = 2048;

    private static readonly string[] AsymmetricTypes = ["System.Security.Cryptography.RSA", "System.Security.Cryptography.DSA"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var (size, algorithm) = node switch
            {
                BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var first, ..] } creation
                    when Algorithm(model.GetTypeInfo(creation, ct).Type) is { } a => (Bits(first.Expression, model, ct), a),
                InvocationExpressionSyntax { ArgumentList.Arguments: [var only] } invocation
                    when Expressions.NameOf(invocation.Expression) == "Create" && model.GetSymbolInfo(invocation, ct).Symbol is IMethodSymbol method
                        && Algorithm(method.ContainingType) is { } a => (Bits(only.Expression, model, ct), a),
                AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "KeySize" } key } assignment
                    when Algorithm(model.GetTypeInfo(key.Expression, ct).Type) is { } a => (Bits(assignment.Right, model, ct), a),
                _ => default((long?, string?)),
            };
            if (size is { } bits && algorithm is not null && bits < MinimumBits)
            {
                yield return new RuleMatch(
                    node,
                    $"A {bits}-bit {algorithm} key is too short: keys under {MinimumBits} bits can be broken (CWE-326). Use at least {MinimumBits} bits (3072 for use beyond 2030), or an elliptic-curve key.");
            }
        }
    }

    private static long? Bits(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(expression, ct).Type?.SpecialType == SpecialType.System_Int32 ? Expressions.IntegerConstant(expression, model, ct) : null;

    private static string? Algorithm(ITypeSymbol? type) =>
        TypeRef.SelfAndBases(type).Select(t => AsymmetricTypes.FirstOrDefault(t.Is)).FirstOrDefault(a => a is not null) is { } found
            ? found[(found.LastIndexOf('.') + 1)..]
            : null;
}
