using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>default:</c> sections with only <c>break</c>, and <c>case</c> labels that fall through to <c>default</c>.
/// </summary>
[LydiusRule(
    "csharp/redundant-default-case",
    FindingKind.Sast,
    "Default case that does nothing",
    Severity.Info,
    "default: sections with only break, and case labels that fall through to default.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3532",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantDefaultCaseRule : CSharpNodeRule<SwitchSectionSyntax>
{
    protected override RuleMatch? Check(SwitchSectionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Labels.Any(l => l is DefaultSwitchLabelSyntax) && !node.DescendantTrivia().Any(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia))
        {
            if (node.Labels.Count > 1 && node.Labels.All(l => l is CaseSwitchLabelSyntax or DefaultSwitchLabelSyntax))
            {
                return At(node.Labels.First(l => l is CaseSwitchLabelSyntax), "This case does what default does. Remove the label.");
            }

            return node.Statements is [BreakStatementSyntax] ? At(node.Labels[0], "This default does nothing. Remove it, or say why in a comment.") : null;
        }

        return null;
    }
}
