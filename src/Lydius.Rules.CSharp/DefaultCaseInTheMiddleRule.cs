using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>default</c> sections that are neither the first nor the last.
/// </summary>
[LydiusRule(
    "csharp/default-case-in-the-middle",
    FindingKind.Sast,
    "default between the other cases",
    Severity.Low,
    "default sections that are neither the first nor the last.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4524",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultCaseInTheMiddleRule : CSharpNodeRule<DefaultSwitchLabelSyntax>
{
    protected override RuleMatch? Check(DefaultSwitchLabelSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is SwitchSectionSyntax { Parent: SwitchStatementSyntax type } section && type.Sections.IndexOf(section) is > 0 and var index && index < type.Sections.Count - 1
            ? At(node, "Readers look for default at the end. Move it there.")
            : null;
}
