using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Arrays.asList(new String[] { "a" })</c>, <c>String.format("…", new Object[] { a })</c>.
/// </summary>
[LydiusRule(
    "java/redundant-varargs-array",
    FindingKind.Sast,
    "Array made for variable arguments",
    Severity.Info,
    "Arrays.asList(new String[] { \"a\" }), String.format(\"…\", new Object[] { a }).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3878",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantVarargsArrayRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsStaticCall(node, "java.util.Arrays", "asList") || J.IsStaticCall(node, "java.lang.String", "format") || J.IsStaticCall(node, "java.util.List", "of")) && J.Arg(node, J.Args(node).Count - 1) is { Kind: "array_creation_expression" } array && array.Field("value") is not null && array.Field("type")?.Kind != "integral_type" ? At(array, "Pass the values themselves.") : null;
}
