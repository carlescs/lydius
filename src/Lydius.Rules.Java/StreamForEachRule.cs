using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>list.stream().forEach(…)</c>.
/// </summary>
[LydiusRule(
    "java/stream-for-each",
    FindingKind.Sast,
    "stream() only for forEach",
    Severity.Info,
    "list.stream().forEach(…).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3706",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class StreamForEachRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "forEach" && J.Receiver(node) is { } stream && J.Name(stream) == "stream" && J.Args(stream).Count == 0 && J.Receiver(stream)?.Text != "Arrays" ? At(node, "Collections have forEach themselves.") : null;
}
