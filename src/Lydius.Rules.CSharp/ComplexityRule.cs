using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Which complexity metric <see cref="ComplexityRule"/> calculates.</summary>
public enum ComplexityCalculation
{
    Cyclomatic,
    Cognitive,
}

/// <summary>
/// Methods, constructors, destructors and operators whose complexity is above the maximum: they have too many paths
/// or hard-to-read control flow. Each project sets the calculation (<c>calculation</c>, <see cref="DefaultCalculation"/>
/// until set) and maximum (<c>max</c>, <see cref="DefaultMaximum"/> until set) on its Rules tab. The match sits on
/// the parameter list, so editing the body does not change the finding's identity.
/// </summary>
/// <param name="maximum">The highest complexity that is not reported.</param>
/// <param name="calculation">Which complexity calculation to use.</param>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Complexity",
    Severity.Low,
    "Methods, constructors and operators whose complexity is above the project's maximum (15 unless the project sets another).",
    HelpUri = "https://en.wikipedia.org/wiki/Programming_complexity")]
[RuleParameter(
    CalculationParameter,
    RuleParameterType.Choice,
    "Calculation",
    "How complexity is calculated: Cyclomatic counts paths through the method; Cognitive measures how hard the control flow is to read.",
    Default = CyclomaticCalculation,
    Options = [CyclomaticCalculation, CognitiveCalculation])]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum complexity",
    "The highest complexity a method may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class ComplexityRule(
    int maximum = ComplexityRule.DefaultMaximum,
    ComplexityCalculation calculation = ComplexityCalculation.Cyclomatic) : ICSharpRule
{
    /// <summary>The rule id.</summary>
    public const string RuleId = "csharp/complexity";

    /// <summary>The parameter selecting the complexity calculation.</summary>
    public const string CalculationParameter = "calculation";

    /// <summary>Option value for McCabe's cyclomatic complexity.</summary>
    public const string CyclomaticCalculation = "Cyclomatic";

    /// <summary>Option value for SonarSource-style cognitive complexity.</summary>
    public const string CognitiveCalculation = "Cognitive";

    /// <summary>The calculation of a project that never set one.</summary>
    public const string DefaultCalculation = CyclomaticCalculation;

    /// <summary>The parameter holding the project's maximum.</summary>
    public const string MaximumParameter = "max";

    /// <summary>The maximum of a project that never set one.</summary>
    public const int DefaultMaximum = 15;

    /// <summary>Takes the calculation and maximum from the project's <see cref="RuleParameters"/>.</summary>
    public ComplexityRule(RuleParameters parameters)
        : this(
            (parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum),
            ParseCalculation(parameters.GetString(CalculationParameter, DefaultCalculation)))
    {
    }

    /// <summary>The highest complexity a member may have without being reported.</summary>
    public int Maximum { get; } = maximum >= 0 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    /// <summary>Which complexity metric this rule calculates.</summary>
    public ComplexityCalculation Calculation { get; } = Enum.IsDefined(calculation)
        ? calculation
        : throw new ArgumentOutOfRangeException(nameof(calculation));

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var member in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (member.Body is null && member.ExpressionBody is null)
            {
                continue;
            }

            var breakdown = Calculation == ComplexityCalculation.Cognitive
                ? CognitiveComplexity.Analyze(member, Maximum, model)
                : CyclomaticComplexity.Analyze(member, Maximum);
            if (breakdown.Complexity > Maximum)
            {
                var label = Calculation == ComplexityCalculation.Cognitive ? "cognitive" : "cyclomatic";
                yield return new RuleMatch(
                    member.ParameterList,
                    $"'{NameOf(member)}' has a {label} complexity of {breakdown.Complexity}, above the maximum of {Maximum}. Split it into smaller methods.",
                    SnippetNode: member,
                    Complexity: breakdown);
            }
        }
    }

    private static ComplexityCalculation ParseCalculation(string? value) =>
        string.Equals(value, CognitiveCalculation, StringComparison.OrdinalIgnoreCase)
            ? ComplexityCalculation.Cognitive
            : ComplexityCalculation.Cyclomatic;

    private static string NameOf(BaseMethodDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax m => m.Identifier.ValueText,
        ConstructorDeclarationSyntax c => c.Identifier.ValueText,
        DestructorDeclarationSyntax d => "~" + d.Identifier.ValueText,
        OperatorDeclarationSyntax o => "operator " + o.OperatorToken.ValueText,
        ConversionOperatorDeclarationSyntax c => "operator " + c.Type,
        _ => "member",
    };
}
