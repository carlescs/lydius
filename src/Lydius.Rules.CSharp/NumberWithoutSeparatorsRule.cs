using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Numbers of seven digits or more without <c>_</c>: <c>1000000</c> or <c>10000000</c>?
/// </summary>
[LydiusRule(
    "csharp/number-without-separators",
    FindingKind.Sast,
    "Large number without separators",
    Severity.Info,
    "Numbers of seven digits or more without _: 1000000 or 10000000?",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2148",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NumberWithoutSeparatorsRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.NumericLiteralExpression) && node.Token.Text.TakeWhile(char.IsAsciiDigit).Count() > 6 && !node.Token.Text.Contains('.', StringComparison.Ordinal) ? At(node, "Group the digits: 1_000_000.") : null;
}
