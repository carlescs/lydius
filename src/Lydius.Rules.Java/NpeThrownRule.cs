using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>throw new NullPointerException()</c>.
/// </summary>
[LydiusRule(
    "java/npe-thrown",
    FindingKind.Sast,
    "NullPointerException thrown",
    Severity.Low,
    "throw new NullPointerException().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1695",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NpeThrownRule() : JavaNodeRule("throw_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node.NamedChildren.FirstOrDefault(), "java.lang.NullPointerException") ? At(node, "It looks like a mistake in the code. Use Objects.requireNonNull, or IllegalArgumentException.") : null;
}
