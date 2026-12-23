using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch (Exception e)</c> that does not throw it on.
/// </summary>
[LydiusRule(
    "java/catch-all",
    FindingKind.Sast,
    "Exception caught where nothing throws it",
    Severity.Low,
    "catch (Exception e) that does not throw it on.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2221",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CatchAllRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Caught(node).Any(t => node.Tree.IsType(t, "java.lang.Exception")) && !node.Descendants("throw_statement").Any() && !J.IsInTest(node) && J.Method(node)?.Field("name")?.Text is not ("main" or "run") ? At(node, "This also takes mistakes such as null values. Catch the types that can be thrown.") : null;
}
