using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>switch</c> statements inside another <c>switch</c>.
/// </summary>
[LydiusRule(
    "csharp/nested-switch",
    FindingKind.Sast,
    "Nested switch",
    Severity.Low,
    "switch statements inside another switch.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1821",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedSwitchRule : CSharpNodeRule<SwitchStatementSyntax>
{
    protected override RuleMatch? Check(SwitchStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Ancestors().TakeWhile(a => a is not (MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).Any(a => a is SwitchStatementSyntax) ? At(node, node.SwitchKeyword, "Move the inner switch to a method of its own.") : null;
}
