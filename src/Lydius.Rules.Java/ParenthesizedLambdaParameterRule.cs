using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(x) -&gt; x + 1</c>.
/// </summary>
[LydiusRule(
    "java/parenthesized-lambda-parameter",
    FindingKind.Sast,
    "Parentheses around one lambda parameter",
    Severity.Info,
    "(x) -> x + 1.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1611",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ParenthesizedLambdaParameterRule() : JavaNodeRule("lambda_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("parameters") is { Kind: "inferred_parameters" } parameters && parameters.NamedChildren.Count() == 1 ? At(parameters, "The parentheses are not needed.") : null;
}
