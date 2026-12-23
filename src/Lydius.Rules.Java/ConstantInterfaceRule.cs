using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that implement it get the constants as part of their API.
/// </summary>
[LydiusRule(
    "java/constant-interface",
    FindingKind.Sast,
    "Interface with only constants",
    Severity.Low,
    "Classes that implement it get the constants as part of their API.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1214",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ConstantInterfaceRule() : JavaNodeRule("interface_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Members(node).ToList() is { Count: > 0 } members && members.TrueForAll(m => m.Kind == "constant_declaration") && !J.Annotations(node).Any() && !J.Interfaces(node).Any() ? At(node.Field("name")!, "Use a final class with a private constructor, or an enum.") : null;
}
