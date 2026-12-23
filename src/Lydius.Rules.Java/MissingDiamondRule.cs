using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>List&lt;String&gt; a = new ArrayList&lt;String&gt;()</c>, where <c>&lt;&gt;</c> is enough.
/// </summary>
[LydiusRule(
    "java/missing-diamond",
    FindingKind.Sast,
    "Type arguments written twice",
    Severity.Info,
    "List<String> a = new ArrayList<String>(), where <> is enough.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2293",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MissingDiamondRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type") is { Kind: "generic_type" } type && type.NamedChildren.Last() is { Kind: "type_arguments" } arguments && arguments.NamedChildren.Any() && node.Parent is { Kind: "variable_declarator" } declarator && declarator.Parent?.Field("type") is { Kind: "generic_type" } declared && J.Same(declared.NamedChildren.Last(), arguments) && !node.NamedChildren.Any(c => c.Kind == "class_body") ? At(arguments, "Write <>.") : null;
}
