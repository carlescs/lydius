using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>catch</c> and <c>catch (Exception)</c> without a filter that do not throw again: they also hide bugs such as
/// null references.
/// </summary>
[LydiusRule(
    "csharp/catch-all",
    FindingKind.Sast,
    "Every exception caught",
    Severity.Low,
    "catch and catch (Exception) without a filter that do not throw again: they also hide bugs such as null references.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2221",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CatchAllRule : CSharpNodeRule<CatchClauseSyntax>
{
    protected override RuleMatch? Check(CatchClauseSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Filter is null && (node.Declaration is null || Expressions.NameOf(node.Declaration.Type) == "Exception") && !node.Block.DescendantNodes().Any(n => n is ThrowStatementSyntax or ThrowExpressionSyntax)
            ? At(node, node.CatchKeyword, "This also catches bugs. Catch the exceptions you expect.")
            : null;
}
