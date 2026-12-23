using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setAccessible(true)</c> on fields and methods found by reflection.
/// </summary>
[LydiusRule(
    "java/reflection-of-private-members",
    FindingKind.Sast,
    "Access check turned off",
    Severity.Low,
    "setAccessible(true) on fields and methods found by reflection.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3011",
    Group = "Security",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ReflectionOfPrivateMembersRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setAccessible" && J.Arg(node, J.Args(node).Count - 1)?.Kind == "true" ? At(node, "It breaks when the class changes, and in modules. Use its public API.") : null;
}
