using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with more methods, or more fields, than the maximum.
/// </summary>
[LydiusRule(
    "java/too-many-members",
    FindingKind.Sast,
    "Class with too many methods or fields",
    Severity.Low,
    "Classes with more methods, or more fields, than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1448",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum members", "The highest number of methods, and of fields, a class may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class TooManyMembersRule(RuleParameters? parameters = null) : JavaNodeRule("class_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 35;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var methods = J.Members(node).Count(m => m.Kind == "method_declaration");
        var fields = J.Members(node).Count(m => m.Kind == "field_declaration" && !(J.Has(m, "static") && J.Has(m, "final")));
        return methods > maximum || fields > maximum ? At(node.Field("name")!, $"This class has {methods} methods and {fields} fields, above the maximum of {maximum}. Split it.") : null;
    }
}
