using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Getters that throw an exception other than <c>InvalidOperationException</c>, <c>NotSupportedException</c>,
/// <c>NotImplementedException</c> or <c>ObjectDisposedException</c>.
/// </summary>
[LydiusRule(
    "csharp/throwing-getter",
    FindingKind.Sast,
    "Property getter that throws",
    Severity.Low,
    "Getters that throw an exception other than InvalidOperationException, NotSupportedException, NotImplementedException or ObjectDisposedException.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2372",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ThrowingGetterRule : CSharpNodeRule<AccessorDeclarationSyntax>
{
    protected override RuleMatch? Check(AccessorDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.GetAccessorDeclaration) && node.Parent?.Parent is PropertyDeclarationSyntax
            && Facts.OwnNodes(node).OfType<ThrowStatementSyntax>().FirstOrDefault(t => t.Expression is ObjectCreationExpressionSyntax { Type: var type }
                && Expressions.NameOf(type) is not ("InvalidOperationException" or "NotSupportedException" or "NotImplementedException" or "ObjectDisposedException")
                && Facts.IsOrDerives(model.GetTypeInfo(type, ct).Type, "System.Exception")) is { } thrown
            ? At(thrown, "Callers do not expect reading a property to throw. Make it a method, or return a value.")
            : null;
}
