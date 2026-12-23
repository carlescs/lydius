using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>T a = b(); return a;</c>.
/// </summary>
[LydiusRule(
    "java/value-returned-at-once",
    FindingKind.Sast,
    "Variable that is returned at once",
    Severity.Info,
    "T a = b(); return a;.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1488",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ValueReturnedAtOnceRule() : JavaNodeRule("return_statement", "throw_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "identifier" } name && J.Sibling(node, -1) is { Kind: "local_variable_declaration" } declaration && declaration.Fields("declarator").ToList() is [{ } only] && only.Field("name")?.Text == name.Text && !J.Annotations(declaration).Any() ? At(name, "Return the value itself.") : null;
}
