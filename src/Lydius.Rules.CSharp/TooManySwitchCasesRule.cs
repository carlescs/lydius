using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>switch</c> statements with more sections than the project's maximum (30 unless the project sets another).
/// </summary>
[LydiusRule(
    "csharp/too-many-switch-cases",
    FindingKind.Sast,
    "Too many switch cases",
    Severity.Low,
    "switch statements with more sections than the project's maximum (30 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1479",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum cases", "Switch statements with more sections than this are reported.", Default = DefaultMaximum, Minimum = 2, Maximum = 1000)]
public sealed class TooManySwitchCasesRule(RuleParameters? parameters = null) : CSharpNodeRule<SwitchStatementSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 30;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(SwitchStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Sections.Count > maximum ? At(node, node.SwitchKeyword, $"This switch has {node.Sections.Count} cases, more than the {maximum} allowed. A dictionary or polymorphism is easier to extend.") : null;
}
