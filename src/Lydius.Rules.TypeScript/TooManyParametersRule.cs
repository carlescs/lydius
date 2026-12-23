using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions with more parameters than the maximum (constructors whose parameters are injected are left out).
/// </summary>
[LydiusRule(
    "typescript/too-many-parameters",
    FindingKind.Sast,
    "Too many parameters",
    Severity.Low,
    "Functions with more parameters than the maximum (constructors whose parameters are injected are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-107",
    Group = "Maintainability",
    IsCodeSmell = true)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum parameters", "The highest number of parameters a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class TooManyParametersRule(RuleParameters? parameters = null) : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 7;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Parameters(node) is { } parameters && parameters.Count > maximum && !parameters.Exists(p => p.NamedChildren.Any(c => c.Kind is "accessibility_modifier" or "decorator")) ? At(node.Field("name") ?? node, $"This takes {parameters.Count} parameters, above the maximum of {maximum}. Group them in an object.") : null;
}
