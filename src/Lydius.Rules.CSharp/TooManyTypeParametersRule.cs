using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Types and methods with more generic parameters than the project's maximum (3 unless the project sets another).
/// </summary>
[LydiusRule(
    "csharp/too-many-type-parameters",
    FindingKind.Sast,
    "Too many type parameters",
    Severity.Low,
    "Types and methods with more generic parameters than the project's maximum (3 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2436",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum type parameters", "Types and methods with more type parameters than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class TooManyTypeParametersRule(RuleParameters? parameters = null) : CSharpNodeRule<TypeParameterListSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(TypeParameterListSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parameters.Count > maximum ? At(node, $"{node.Parameters.Count} type parameters are hard to keep apart; the maximum is {maximum}.") : null;
}
