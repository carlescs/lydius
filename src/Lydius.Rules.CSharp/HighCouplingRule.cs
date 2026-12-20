using Lydius.Analyzers.CSharp.Metrics;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Types whose efferent coupling (Ce: distinct types the type uses) exceeds the project's maximum (<c>max</c>, 25 by
/// default): they depend on too many collaborators and are harder to change and test. Ce counts every type named in
/// the declaration (base types, attributes, fields, signatures, locals, <c>new</c>, static members and extension-method
/// classes such as <c>Enumerable</c>), framework types included. Keyword types (<c>string</c>, <c>int</c>,
/// <c>object</c>), type parameters and the type itself are left out, and so is what nested types use in their own
/// bodies. A generic type counts its definition and its arguments: <c>List&lt;Order&gt;</c> is <c>List&lt;T&gt;</c>
/// and <c>Order</c>.
/// Off by default: the server or a project turns it on (ADR 0069).
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "High efferent coupling",
    Severity.Low,
    "Classes, structs, records and interfaces that use too many distinct types: efferent coupling (Ce) above the project's maximum (25 unless the project sets another). Framework types count; keyword types such as string and int do not.",
    HelpUri = "https://en.wikipedia.org/wiki/Coupling_(computer_programming)",
    Group = "Architecture",
    EnabledByDefault = false,
    IsCodeSmell = true)]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum efferent coupling",
    "The highest number of distinct non-primitive types a type may depend on without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class HighCouplingRule(int maximum = HighCouplingRule.DefaultMaximum) : ICSharpRule
{
    public const string RuleId = "csharp/high-coupling";
    public const string MaximumParameter = "max";
    public const int DefaultMaximum = 25;

    public int Maximum { get; } = maximum >= 1 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    public HighCouplingRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum))
    {
    }

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var result = CSharpTypeMetrics.Analyze(type, model, ct);
            if (result.EfferentCoupling > Maximum)
            {
                yield return new RuleMatch(
                    type,
                    $"'{type.Identifier.ValueText}' has an efferent coupling (Ce) of {result.EfferentCoupling}, above the maximum of {Maximum}. Split it into smaller types, or put related collaborators behind one type.",
                    Span: type.Identifier.Span,
                    SnippetNode: type);
            }
        }
    }
}
