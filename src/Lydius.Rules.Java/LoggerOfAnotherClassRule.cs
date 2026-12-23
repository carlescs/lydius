using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>getLogger(B.class)</c> in class <c>A</c>.
/// </summary>
[LydiusRule(
    "java/logger-of-another-class",
    FindingKind.Sast,
    "Logger named after another class",
    Severity.Low,
    "getLogger(B.class) in class A.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3416",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LoggerOfAnotherClassRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "getLogger" or "getLog" && J.Arg(node, 0) is { Kind: "class_literal" } type && type.NamedChildren.FirstOrDefault()?.Text is { } name && node.Parent is { Kind: "variable_declarator" } && node.Ancestors().Where(a => a.Kind is "class_declaration" or "enum_declaration" or "interface_declaration" or "record_declaration").Select(a => a.Field("name")!.Text).ToList() is { Count: > 0 } owners && !owners.Contains(name[(name.LastIndexOf('.') + 1)..]) ? At(type, $"The messages seem to come from {name}. Use {owners[0]}.class.") : null;
}
