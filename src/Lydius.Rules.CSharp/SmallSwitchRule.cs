using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>switch</c> statements with fewer than three sections: an <c>if</c> is shorter.
/// </summary>
[LydiusRule(
    "csharp/small-switch",
    FindingKind.Sast,
    "switch with one or two cases",
    Severity.Info,
    "switch statements with fewer than three sections: an if is shorter.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1301",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SmallSwitchRule : CSharpNodeRule<SwitchStatementSyntax>
{
    protected override RuleMatch? Check(SwitchStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Sections.Count < 3 && !node.Sections.Any(s => s.Labels.Count > 2 || s.Labels.Any(l => l is CasePatternSwitchLabelSyntax)) ? At(node, node.SwitchKeyword, "An if says this in fewer lines.") : null;
}
