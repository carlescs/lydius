using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring refuses <c>@InitBinder</c> methods with a result.
/// </summary>
[LydiusRule(
    "java/init-binder-result",
    FindingKind.Sast,
    "@InitBinder that returns something",
    Severity.Medium,
    "Spring refuses @InitBinder methods with a result.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7183",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class InitBinderResultRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "InitBinder") is not null && node.Field("type") is { Kind: not "void_type" } type ? At(type, "Spring refuses this. Return void.") : null;
}
