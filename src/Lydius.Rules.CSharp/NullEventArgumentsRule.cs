using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Events raised with <c>null</c> as their arguments, or as the sender of an instance event: handlers do not expect
/// it.
/// </summary>
[LydiusRule(
    "csharp/null-event-arguments",
    FindingKind.Sast,
    "Event raised with null arguments",
    Severity.Low,
    "Events raised with null as their arguments, or as the sender of an instance event: handlers do not expect it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4220",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NullEventArgumentsRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.ArgumentList.Arguments is [{ Expression: var sender }, { Expression: var arguments }] && (node.Expression switch
            {
                MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Invoke", Expression: var target } => target,
                MemberBindingExpressionSyntax { Name.Identifier.ValueText: "Invoke" } when node.Parent is ConditionalAccessExpressionSyntax conditional => conditional.Expression,
                IdentifierNameSyntax name => name,
                _ => null,
            }) is { } raised && model.GetSymbolInfo(raised, ct).Symbol is IEventSymbol symbol
            && (arguments.IsKind(SyntaxKind.NullLiteralExpression) || sender.IsKind(SyntaxKind.NullLiteralExpression) && !symbol.IsStatic))
        {
            return At(node, arguments.IsKind(SyntaxKind.NullLiteralExpression) ? "Handlers read the arguments without a check. Pass EventArgs.Empty." : "Handlers use the sender. Pass this.");
        }

        return null;
    }
}
