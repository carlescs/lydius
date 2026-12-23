using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Runnable() { public void run() { … } }</c> for the usual functional interfaces.
/// </summary>
[LydiusRule(
    "java/anonymous-class-as-lambda",
    FindingKind.Sast,
    "Anonymous class that could be a lambda",
    Severity.Info,
    "new Runnable() { public void run() { … } } for the usual functional interfaces.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1604",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AnonymousClassAsLambdaRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "class_body") is { } body && body.NamedChildren.Where(c => !J.IsComment(c)).ToList() is [{ Kind: "method_declaration" } only] && J.Args(node).Count == 0 && node.Tree.IsAnyType(node.Field("type"), "java.lang.Runnable", "java.util.concurrent.Callable", "java.util.Comparator", "java.util.function.Function", "java.util.function.Supplier", "java.util.function.Consumer", "java.util.function.Predicate", "java.util.function.BiFunction", "java.io.FileFilter", "java.awt.event.ActionListener") && !only.Descendants("this").Any() ? At(node, "Write a lambda.") : null;
}
