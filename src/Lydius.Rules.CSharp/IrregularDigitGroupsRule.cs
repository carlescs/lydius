using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Numbers whose <c>_</c> separators make groups of different sizes (<c>1_00_000</c>): a digit is probably missing.
/// </summary>
[LydiusRule(
    "csharp/irregular-digit-groups",
    FindingKind.Sast,
    "Digits grouped irregularly",
    Severity.Low,
    "Numbers whose _ separators make groups of different sizes (1_00_000): a digit is probably missing.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3937",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IrregularDigitGroupsRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        var text = node.IsKind(SyntaxKind.NumericLiteralExpression) ? node.Token.Text : string.Empty;
        if (!text.Contains('_', StringComparison.Ordinal))
        {
            return null;
        }

        var isPrefixed = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) || text.StartsWith("0b", StringComparison.OrdinalIgnoreCase);
        text = isPrefixed ? text[2..].TrimStart('_') : text.Split('.', 'e', 'E')[0].TrimEnd('m', 'M', 'd', 'D', 'f', 'F');
        var groups = text.TrimEnd('u', 'U', 'l', 'L').Split('_');
        return groups.Length > 1 && (groups.Skip(1).Select(g => g.Length).Distinct().Count() > 1 || groups[0].Length > groups[1].Length)
            ? At(node, "The groups of digits have different sizes. Check the number, and group every three digits.")
            : null;
    }
}
