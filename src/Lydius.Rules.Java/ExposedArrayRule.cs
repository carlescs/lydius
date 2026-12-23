using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public getters that return a private array field.
/// </summary>
[LydiusRule(
    "java/exposed-array",
    FindingKind.Sast,
    "Array or collection handed out as it is",
    Severity.Low,
    "Public getters that return a private array field.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2384",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ExposedArrayRule() : JavaNodeRule("return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "identifier" or "field_access" } name && J.VariableOf(name) is { IsField: true, Type.Kind: "array_type" } field && J.Has(field.Declaration, "private") && J.Function(node) is { Kind: "method_declaration" } method && J.Has(method, "public") ? At(node, "Callers can change it. Return a copy: clone().") : null;
}
