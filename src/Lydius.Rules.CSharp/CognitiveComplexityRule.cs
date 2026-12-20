using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods, constructors, destructors and operators whose cognitive complexity (<see cref="CognitiveComplexity"/>)
/// is above the project's maximum (<c>max</c>, <see cref="ComplexityRule.DefaultMaximum"/> until set): their control
/// flow is hard to read.
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Cognitive complexity",
    Severity.Low,
    "Methods, constructors and operators whose control flow is hard to read: cognitive complexity above the project's maximum (15 unless the project sets another).",
    HelpUri = "https://www.sonarsource.com/docs/CognitiveComplexity.pdf",
    Group = "Maintainability",
    IsCodeSmell = true)]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum cognitive complexity",
    "The highest cognitive complexity (how hard the control flow is to read) a method may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class CognitiveComplexityRule(int maximum = ComplexityRule.DefaultMaximum) : ComplexityRule(maximum)
{
    /// <summary>The rule id.</summary>
    public const string RuleId = "csharp/cognitive-complexity";

    /// <summary>Takes the maximum from the project's <see cref="RuleParameters"/>.</summary>
    public CognitiveComplexityRule(RuleParameters parameters)
        : this(MaximumOf(parameters))
    {
    }

    protected override string Label => "cognitive";

    protected override ComplexityBreakdown Calculate(BaseMethodDeclarationSyntax member, SemanticModel model) =>
        CognitiveComplexity.Analyze(member, Maximum, model);
}
