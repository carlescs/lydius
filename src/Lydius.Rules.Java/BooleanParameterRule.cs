using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public methods whose body is an <c>if</c> on a boolean parameter.
/// </summary>
[LydiusRule(
    "java/boolean-parameter",
    FindingKind.Sast,
    "Boolean parameter that picks what to do",
    Severity.Info,
    "Public methods whose body is an if on a boolean parameter.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2301",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class BooleanParameterRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && node.Field("body") is { } body && J.Only(body) is { Kind: "if_statement" } only && only.Field("alternative") is not null && J.Inner(only.Field("condition")!) is { Kind: "identifier" } name && J.Parameters(node).Exists(p => J.ParameterName(p) == name.Text && p.Field("type")?.Kind == "boolean_type") && J.Annotation(node, "Override") is null ? At(name, "Callers write f(true), which says nothing. Make two methods.") : null;
}
