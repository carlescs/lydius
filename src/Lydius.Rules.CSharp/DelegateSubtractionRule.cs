using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Multicast delegates subtracted from each other (<c>all - (first + third)</c>), which removes nothing unless the
/// second list appears in the first in the same order.
/// </summary>
[LydiusRule(
    "csharp/delegate-subtraction",
    FindingKind.Sast,
    "Delegates subtracted from a chain",
    Severity.Low,
    "Multicast delegates subtracted from each other (all - (first + third)), which removes nothing unless the second list appears in the first in the same order.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3172",
    Group = "Reliability")]
public sealed class DelegateSubtractionRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.SubtractExpression) && model.GetTypeInfo(node, ct).Type is { TypeKind: TypeKind.Delegate }
            ? At(node, "Subtracting delegates only removes an exact run of handlers, so this may remove nothing. Keep the handlers in a list, or use an event.")
            : null;
}
