using Lydius.Analyzers.CSharp.Metrics;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Types whose LCOM4 (Lack of Cohesion of Methods: connected components of methods sharing fields or calls)
/// exceeds the project's maximum (<c>max</c>, 1 by default): they likely mix unrelated responsibilities.
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Low cohesion (LCOM4)",
    Severity.Low,
    "Types whose methods form multiple disconnected groups (LCOM4 above the maximum) likely mix unrelated responsibilities.",
    HelpUri = "https://en.wikipedia.org/wiki/Coupling_(computer_programming)",
    Group = "Architecture")]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum LCOM4",
    "The highest LCOM4 (connected method-field components) a type may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 100)]
public sealed class LowCohesionRule(int maximum = LowCohesionRule.DefaultMaximum) : ICSharpRule
{
    public const string RuleId = "csharp/low-cohesion";
    public const string MaximumParameter = "max";
    public const int DefaultMaximum = 1;

    public int Maximum { get; } = maximum >= 1 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    public LowCohesionRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum))
    {
    }

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var result = CSharpTypeMetrics.Analyze(type, model, ct);
            if (result.Lcom4 > Maximum)
            {
                yield return new RuleMatch(
                    type,
                    $"'{type.Identifier.ValueText}' has an LCOM4 cohesion score of {result.Lcom4} ({result.MethodCount} methods, {result.FieldCount} fields), above the maximum of {Maximum}. Consider splitting into focused types.",
                    Span: type.Identifier.Span,
                    SnippetNode: type);
            }
        }
    }
}
