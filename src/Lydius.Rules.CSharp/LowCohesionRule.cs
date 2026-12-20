using Lydius.Analyzers.CSharp.Metrics;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Types whose LCOM4 (Lack of Cohesion of Methods, version 4) exceeds the project's maximum (<c>max</c>, 1 by default):
/// they likely mix unrelated responsibilities. LCOM4 puts two methods in the same group when they use a common field,
/// auto-property or primary-constructor parameter of the type, or one calls the other, and counts the groups: 1 means
/// one cohesive whole, 2 or more means separate groups that could be separate types. Properties with a body count as
/// methods when they use such state or another member. Constructors are left out; a type without methods or fields
/// scores 0 and is never reported. Off by default: the server or a project turns it on (ADR 0069).
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Low cohesion (LCOM4)",
    Severity.Low,
    "Types whose methods split into groups that share no field and never call each other: LCOM4 (the number of groups) above the project's maximum (1 unless the project sets another). Each group is a candidate for its own type.",
    HelpUri = "https://en.wikipedia.org/wiki/Cohesion_(computer_science)",
    Group = "Architecture",
    EnabledByDefault = false,
    IsCodeSmell = true)]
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
