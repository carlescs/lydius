using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>readObject</c> is called by one thread, for an object no other has.
/// </summary>
[LydiusRule(
    "java/synchronized-read-object",
    FindingKind.Sast,
    "Synchronized readObject",
    Severity.Low,
    "readObject is called by one thread, for an object no other has.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2675",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SynchronizedReadObjectRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "readObject" } name && J.Has(node, "synchronized") && J.Parameters(node).Count == 1 ? At(name, "No other thread has the object yet. Remove synchronized.") : null;
}
