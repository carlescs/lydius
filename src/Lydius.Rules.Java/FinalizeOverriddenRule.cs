using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>finalize()</c> methods: they run late or never, and Java will remove them.
/// </summary>
[LydiusRule(
    "java/finalize-overridden",
    FindingKind.Sast,
    "finalize overridden",
    Severity.Medium,
    "finalize() methods: they run late or never, and Java will remove them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1113",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class FinalizeOverriddenRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "finalize" } name && J.Parameters(node).Count == 0 && node.Field("body") is { } body && J.Statements(body).Count > 0 ? At(name, "It runs late or never, and Java will remove it. Implement AutoCloseable, or use a Cleaner.") : null;
}
