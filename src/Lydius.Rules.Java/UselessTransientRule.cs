using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes without a superclass or an interface are not <c>Serializable</c>, so the word does nothing.
/// </summary>
[LydiusRule(
    "java/useless-transient",
    FindingKind.Sast,
    "transient in a class that is not serialized",
    Severity.Info,
    "Classes without a superclass or an interface are not Serializable, so the word does nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2065",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessTransientRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "transient") && J.Owner(node) is { Kind: "class_declaration" } type && J.Superclass(type) is null && !J.Interfaces(type).Any() && !J.Annotations(type).Any() ? At(node, "The class is not Serializable, so transient does nothing. Remove it.") : null;
}
