using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods named like their class, which look like a constructor with a return type by mistake.
/// </summary>
[LydiusRule(
    "java/method-named-like-class",
    FindingKind.Sast,
    "Method with the name of the class",
    Severity.Medium,
    "Methods named like their class, which look like a constructor with a return type by mistake.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1223",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class MethodNamedLikeClassRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && J.Owner(node)?.Field("name")?.Text == name.Text ? At(name, "This is no constructor. Remove the return type, or rename it.") : null;
}
