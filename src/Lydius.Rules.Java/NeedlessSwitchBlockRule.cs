using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>case A -&gt; { yield 1; }</c> and <c>case A -&gt; { f(); break; }</c>, where the arrow says it.
/// </summary>
[LydiusRule(
    "java/needless-switch-block",
    FindingKind.Sast,
    "Switch arrow with a needless yield or break",
    Severity.Info,
    "case A -> { yield 1; } and case A -> { f(); break; }, where the arrow says it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6205",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NeedlessSwitchBlockRule() : JavaNodeRule("switch_rule")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.NamedChildren.LastOrDefault() is { Kind: "block" } body && J.Statements(body) is { Count: > 0 } statements && (statements is [{ Kind: "yield_statement" }] || statements[^1] is { Kind: "break_statement" } last && !last.NamedChildren.Any()))
        {
            return At(statements[^1], statements[^1].Kind == "yield_statement" ? "Write the value after the arrow." : "Nothing falls through an arrow. Remove break.");
        }

        return null;
    }
}
