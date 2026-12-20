using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods, constructors, destructors and operators whose cyclomatic complexity (<see cref="CyclomaticComplexity"/>)
/// is above the project's maximum (<c>max</c>, <see cref="ComplexityRule.DefaultMaximum"/> until set): they have too
/// many paths to test.
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Cyclomatic complexity",
    Severity.Low,
    "Methods, constructors and operators with too many paths: cyclomatic complexity above the project's maximum (15 unless the project sets another).",
    HelpUri = "https://en.wikipedia.org/wiki/Cyclomatic_complexity",
    Group = "Maintainability",
    IsCodeSmell = true)]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum cyclomatic complexity",
    "The highest cyclomatic complexity (paths through the method) a method may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class CyclomaticComplexityRule(int maximum = ComplexityRule.DefaultMaximum) : ComplexityRule(maximum)
{
    /// <summary>The rule id.</summary>
    public const string RuleId = "csharp/cyclomatic-complexity";

    /// <summary>Takes the maximum from the project's <see cref="RuleParameters"/>.</summary>
    public CyclomaticComplexityRule(RuleParameters parameters)
        : this(MaximumOf(parameters))
    {
    }

    protected override string Label => "cyclomatic";

    protected override ComplexityBreakdown Calculate(BaseMethodDeclarationSyntax member, SemanticModel model) =>
        CyclomaticComplexity.Analyze(member, Maximum);
}
