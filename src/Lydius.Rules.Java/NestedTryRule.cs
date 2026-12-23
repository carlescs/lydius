using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>try</c> statements with a <c>catch</c> directly in the body of another.
/// </summary>
[LydiusRule(
    "java/nested-try",
    FindingKind.Sast,
    "try in a try",
    Severity.Info,
    "try statements with a catch directly in the body of another.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1141",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedTryRule() : JavaNodeRule("try_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.Any(c => c.Kind == "catch_clause") && node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "lambda_expression" or "catch_clause" or "finally_clause" or "class_body")).Any(a => a.Kind is "try_statement" or "try_with_resources_statement") ? At(node, "Move the inner one to a method.") : null;
}
