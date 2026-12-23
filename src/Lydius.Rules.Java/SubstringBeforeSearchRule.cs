using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.substring(3).startsWith("a")</c>, which <c>startsWith("a", 3)</c> does.
/// </summary>
[LydiusRule(
    "java/substring-before-search",
    FindingKind.Sast,
    "Copy made only to search it",
    Severity.Info,
    "text.substring(3).startsWith(\"a\"), which startsWith(\"a\", 3) does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4635",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SubstringBeforeSearchRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "startsWith" or "indexOf" && J.Args(node).Count == 1 && J.Receiver(node) is { } copy && J.Name(copy) == "substring" && J.Args(copy).Count == 1 ? At(node, $"Pass the position to {J.Name(node)} instead.") : null;
}
