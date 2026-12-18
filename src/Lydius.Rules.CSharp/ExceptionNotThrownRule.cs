using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Exceptions created in a statement of their own and dropped (<c>new ArgumentException("…");</c>), where
/// <c>throw</c> was forgotten: the error is never raised and the code goes on (CWE-390). Types are matched through
/// their base classes; unresolved types by a name ending in <c>Exception</c>.
/// </summary>
[LydiusRule(
    "csharp/exception-not-thrown",
    FindingKind.Sast,
    "Exception created but not thrown",
    Severity.Medium,
    "Exceptions created in a statement of their own without throw.",
    HelpUri = "https://cwe.mitre.org/data/definitions/390.html",
    Group = "Reliability")]
public sealed class ExceptionNotThrownRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in root.DescendantNodes().OfType<ExpressionStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (statement.Expression is BaseObjectCreationExpressionSyntax creation && IsException(creation, model, ct))
            {
                yield return new RuleMatch(
                    creation,
                    "This exception is created and dropped, so the error is never raised and the code carries on (CWE-390). Add 'throw', or remove the statement.");
            }
        }
    }

    private static bool IsException(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        var type = model.GetTypeInfo(creation, ct).Type;
        if (type is { TypeKind: not TypeKind.Error })
        {
            return TypeRef.SelfAndBases(type).Any(t => t.Is("System.Exception"));
        }

        return creation is ObjectCreationExpressionSyntax { Type: var written }
            && Expressions.NameOf(written)?.EndsWith("Exception", StringComparison.Ordinal) == true;
    }
}
