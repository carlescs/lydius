using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>switch</c> statements without a <c>default</c> section: a new value is ignored in silence.
/// </summary>
[LydiusRule(
    "csharp/switch-without-default",
    FindingKind.Sast,
    "switch statement without default",
    Severity.Low,
    "switch statements without a default section: a new value is ignored in silence.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-131",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwitchWithoutDefaultRule : CSharpNodeRule<SwitchStatementSyntax>
{
    protected override RuleMatch? Check(SwitchStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Sections.Any(s => s.Labels.Any(l => l is DefaultSwitchLabelSyntax)) ? At(node, node.SwitchKeyword, "Values without a case are ignored in silence. Add a default that handles or rejects them.") : null;
}
