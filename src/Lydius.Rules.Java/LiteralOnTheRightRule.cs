using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a.equals("b")</c> throws when <c>a</c> is <c>null</c>; <c>"b".equals(a)</c> does not.
/// </summary>
[LydiusRule(
    "java/literal-on-the-right",
    FindingKind.Sast,
    "Text literal on the right of equals",
    Severity.Info,
    "a.equals(\"b\") throws when a is null; \"b\".equals(a) does not.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1132",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LiteralOnTheRightRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "equals" or "equalsIgnoreCase" && J.Arg(node, 0)?.Kind == "string_literal" && J.Receiver(node) is { Kind: not "string_literal" } ? At(node, "This throws for null. Put the literal first.") : null;
}
