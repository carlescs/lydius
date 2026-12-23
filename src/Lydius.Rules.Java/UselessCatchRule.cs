using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch (E e) { throw e; }</c> as the last of a <c>try</c>.
/// </summary>
[LydiusRule(
    "java/useless-catch",
    FindingKind.Sast,
    "catch that only throws again",
    Severity.Low,
    "catch (E e) { throw e; } as the last of a try.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2737",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessCatchRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { } body && J.Only(body) is { Kind: "throw_statement" } only && only.NamedChildren.FirstOrDefault()?.Text == node.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name")?.Text && !node.Parent!.NamedChildren.SkipWhile(c => !c.Equals(node)).Skip(1).Any(c => c.Kind == "catch_clause") && !J.HasComment(body) ? At(node, "This changes nothing. Remove it.") : null;
}
