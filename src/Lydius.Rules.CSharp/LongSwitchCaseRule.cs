using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>case</c> sections with more lines than the project's maximum (15 unless the project sets another).
/// </summary>
[LydiusRule(
    "csharp/long-switch-case",
    FindingKind.Sast,
    "Long switch case",
    Severity.Low,
    "case sections with more lines than the project's maximum (15 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1151",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "Sections with more lines than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class LongSwitchCaseRule(RuleParameters? parameters = null) : CSharpNodeRule<SwitchSectionSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(SwitchSectionSyntax node, SemanticModel model, CancellationToken ct)
    {
        var span = node.GetLocation().GetLineSpan();
        var lines = span.EndLinePosition.Line - span.StartLinePosition.Line;
        return lines > maximum ? At(node, node.Labels[0].GetFirstToken(), $"This case has {lines} lines, more than the {maximum} allowed. Move it to a method.") : null;
    }
}
