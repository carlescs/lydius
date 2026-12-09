using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Certificate validation callbacks that accept everything: <c>(_, _, _, _) =&gt; true</c> (or a method
/// or anonymous method that only returns true) assigned to <c>ServerCertificateCustomValidationCallback</c>,
/// <c>RemoteCertificateValidationCallback</c> or <c>ServicePointManager.ServerCertificateValidationCallback</c>,
/// or passed as a <c>RemoteCertificateValidationCallback</c>; and <c>DangerousAcceptAnyServerCertificateValidator</c>.
/// </summary>
[LydiusRule(
    "csharp/tls-validation-disabled",
    FindingKind.Sast,
    "TLS validation disabled",
    Severity.High,
    "Certificate validation callbacks that always return true.",
    HelpUri = "https://cwe.mitre.org/data/definitions/295.html",
    Group = "Cryptography")]
public sealed class TlsValidationRule : ICSharpRule
{
    private const string Message =
        "TLS certificate validation is disabled: any certificate, including an attacker's, is accepted (CWE-295). Validate the certificate, or trust a specific certificate or CA.";

    private static readonly HashSet<string> CallbackMembers = new(StringComparer.Ordinal)
    {
        "ServerCertificateCustomValidationCallback",
        "ServerCertificateValidationCallback",
        "RemoteCertificateValidationCallback",
        "CertificateValidationCallback",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        var reported = new HashSet<SyntaxNode>();
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case AssignmentExpressionSyntax assignment
                    when assignment.Kind() is SyntaxKind.SimpleAssignmentExpression or SyntaxKind.AddAssignmentExpression
                    && MemberName(assignment.Left) is { } member && CallbackMembers.Contains(member)
                    && AcceptsAll(assignment.Right, model, ct):
                    reported.Add(assignment.Right);
                    yield return new RuleMatch(assignment, Message);
                    break;

                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "DangerousAcceptAnyServerCertificateValidator" } access:
                    yield return new RuleMatch(access, Message);
                    break;

                case ArgumentSyntax argument
                    when !reported.Contains(argument.Expression)
                    && model.GetTypeInfo(argument.Expression, ct).ConvertedType?.Name == "RemoteCertificateValidationCallback"
                    && AcceptsAll(argument.Expression, model, ct):
                    yield return new RuleMatch(argument, Message);
                    break;
            }
        }
    }

    private static string? MemberName(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
        _ => null,
    };

    /// <summary>True when the callback returns true on every path.</summary>
    internal static bool AcceptsAll(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > 3)
        {
            return false;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return AcceptsAll(p.Expression, model, ct, depth);
            case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "DangerousAcceptAnyServerCertificateValidator" }:
                return true;
            case LambdaExpressionSyntax lambda:
                return lambda.ExpressionBody is { } body ? IsTrue(body, model, ct) : OnlyReturnsTrue(lambda.Block, model, ct);
            case AnonymousMethodExpressionSyntax anonymous:
                return OnlyReturnsTrue(anonymous.Block, model, ct);
            case ObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 1 } creation:
                return AcceptsAll(creation.ArgumentList.Arguments[0].Expression, model, ct, depth + 1);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                return MethodAcceptsAll(expression, model, ct);
            default:
                return false;
        }
    }

    /// <summary>A method group (or local function) passed as the callback: whether its body returns true on every path.</summary>
    private static bool MethodAcceptsAll(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        var symbol = model.GetSymbolInfo(expression, ct);
        var method = symbol.Symbol as IMethodSymbol ?? symbol.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
        foreach (var reference in method?.DeclaringSyntaxReferences ?? [])
        {
            var declaration = reference.GetSyntax(ct);
            var declarationModel = declaration.SyntaxTree == model.SyntaxTree ? model : model.Compilation.GetSemanticModel(declaration.SyntaxTree);
            switch (declaration)
            {
                case MethodDeclarationSyntax m:
                    return ReturnsTrue(m.ExpressionBody, m.Body, declarationModel, ct);
                case LocalFunctionStatementSyntax f:
                    return ReturnsTrue(f.ExpressionBody, f.Body, declarationModel, ct);
            }
        }

        return false;
    }

    private static bool ReturnsTrue(ArrowExpressionClauseSyntax? expressionBody, BlockSyntax? body, SemanticModel model, CancellationToken ct) =>
        expressionBody is { } e ? IsTrue(e.Expression, model, ct) : OnlyReturnsTrue(body, model, ct);

    private static bool OnlyReturnsTrue(BlockSyntax? block, SemanticModel model, CancellationToken ct)
    {
        if (block is null)
        {
            return false;
        }

        // Returns of nested lambdas and local functions belong to them, not to this callback.
        var returns = block.DescendantNodes(n => n is not (LambdaExpressionSyntax or AnonymousMethodExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ReturnStatementSyntax>()
            .ToList();
        return returns.Count > 0 && returns.All(r => r.Expression is { } e && IsTrue(e, model, ct));
    }

    private static bool IsTrue(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: true }
        || expression.IsKind(SyntaxKind.TrueLiteralExpression);
}
