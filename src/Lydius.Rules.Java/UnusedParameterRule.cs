using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Parameters of private methods that the body never names.
/// </summary>
[LydiusRule(
    "java/unused-parameter",
    FindingKind.Sast,
    "Unused parameter of a private method",
    Severity.Low,
    "Parameters of private methods that the body never names.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1172",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedParameterRule() : JavaNodeRule("formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { Kind: "method_declaration" } method && J.Has(method, "private") && !J.Annotations(method).Any() && !J.Annotations(node).Any() && method.Field("body") is { } body && node.Field("name") is { } name && !body.Descendants("identifier").Any(i => i.Text == name.Text) && method.Field("name")?.Text is not ("readObject" or "writeObject") && !method.Tree.Text.Contains($"::{method.Field("name")?.Text}", StringComparison.Ordinal) && J.Only(body) is not { Kind: "throw_statement" }
            ? At(name, $"Nothing uses {name.Text}. Remove it.") : null;
}
