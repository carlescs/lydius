using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>clone()</c> methods in classes that are not <c>Cloneable</c>, or that do not call <c>super.clone()</c>.
/// </summary>
[LydiusRule(
    "java/clone-without-cloneable",
    FindingKind.Sast,
    "clone overridden",
    Severity.Medium,
    "clone() methods in classes that are not Cloneable, or that do not call super.clone().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1182",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class CloneWithoutCloneableRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "clone" } name && J.Parameters(node).Count == 0 && node.Field("body") is { } body && J.Owner(node) is { Kind: "class_declaration" } type && (J.Superclass(type) is null && !J.Implements(type, "java.lang.Cloneable") || !J.Has(type, "final") && !body.Descendants("super").Any()) && !body.Descendants("throw_statement").Any() ? At(name, "Copies of a subclass get the wrong type, or this throws. Write a copy constructor.") : null;
}
