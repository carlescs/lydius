using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods and constructors with more parameters than the maximum (overrides are left out).
/// </summary>
[LydiusRule(
    "java/too-many-parameters",
    FindingKind.Sast,
    "Too many parameters",
    Severity.Low,
    "Methods and constructors with more parameters than the maximum (overrides are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-107",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum parameters", "The highest number of parameters a method may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class TooManyParametersRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration", "constructor_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 7;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Parameters(node).Count is var count && count > maximum && J.Annotation(node, "Override", "JsonCreator", "Bean", "Autowired", "Inject") is null ? At(node.Field("name")!, $"This takes {count} parameters, above the maximum of {maximum}. Group them in a record.") : null;
}
