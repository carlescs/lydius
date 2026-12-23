using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new ThreadLocal&lt;&gt;() { initialValue() … }</c>.
/// </summary>
[LydiusRule(
    "java/thread-local-initial-value",
    FindingKind.Sast,
    "ThreadLocal with an anonymous class",
    Severity.Info,
    "new ThreadLocal<>() { initialValue() … }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4065",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ThreadLocalInitialValueRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.lang.ThreadLocal") && node.NamedChildren.FirstOrDefault(c => c.Kind == "class_body") is { } body && body.NamedChildren.ToList() is [{ Kind: "method_declaration" }] ? At(node, "Use ThreadLocal.withInitial(() -> …).") : null;
}
