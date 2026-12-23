using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch</c> blocks that both log the exception and throw: the log shows it twice.
/// </summary>
[LydiusRule(
    "java/log-and-rethrow",
    FindingKind.Sast,
    "Exception logged and thrown again",
    Severity.Low,
    "catch blocks that both log the exception and throw: the log shows it twice.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2139",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LogAndRethrowRule() : JavaNodeRule("throw_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { Kind: "catch_clause" } clause && clause.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name")?.Text is { } name && clause.Field("body")!.Descendants("method_invocation").FirstOrDefault(c => J.Name(c) is "error" or "warn" or "severe" or "fatal" && J.Args(c).Any(a => a.Text == name)) is { } log && node.Descendants("identifier").Any(i => i.Text == name) ? At(log, "The log shows this twice. Log it, or throw it on.") : null;
}
