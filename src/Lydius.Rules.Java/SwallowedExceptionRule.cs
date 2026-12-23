using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>throw new X("…")</c> in a <c>catch</c> that does not pass the caught exception on.
/// </summary>
[LydiusRule(
    "java/swallowed-exception",
    FindingKind.Sast,
    "Exception replaced by another",
    Severity.Low,
    "throw new X(\"…\") in a catch that does not pass the caught exception on.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1166",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwallowedExceptionRule() : JavaNodeRule("throw_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "object_creation_expression" } created && node.Ancestors().TakeWhile(a => a.Kind is not ("lambda_expression" or "class_body")).FirstOrDefault(a => a.Kind == "catch_clause") is { } clause && clause.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name") is { } name && name.Text != "_" && !clause.Field("body")!.Descendants("identifier").Any(i => i.Text == name.Text) ? At(node, $"The cause is lost. Pass {name.Text} as the last argument.") : null;
}
