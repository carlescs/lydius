using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields (constants aside), local variables and parameters whose name is not camelCase.
/// </summary>
[LydiusRule(
    "java/variable-naming",
    FindingKind.Sast,
    "Variable name in another style",
    Severity.Low,
    "Fields (constants aside), local variables and parameters whose name is not camelCase.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-116",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VariableNamingRule() : JavaNodeRule("variable_declarator", "formal_parameter")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && node.Parent is { } declaration && !(J.Has(declaration, "static") && J.Has(declaration, "final")) && declaration.Kind != "constant_declaration" && (name.Text.Contains('_', StringComparison.Ordinal) && name.Text.Trim('_').Length > 0 || char.IsUpper(name.Text[0])) ? At(name, "Java writes variable names in camelCase.") : null;
}
