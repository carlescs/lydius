using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>static final</c> fields with a constant value whose name is not UPPER_CASE.
/// </summary>
[LydiusRule(
    "java/constant-naming",
    FindingKind.Sast,
    "Constant name in another style",
    Severity.Low,
    "static final fields with a constant value whose name is not UPPER_CASE.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-115",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConstantNamingRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "static") && J.Has(node, "final") && node.Field("declarator") is { } declarator && J.IsLiteral(declarator.Field("value")) && declarator.Field("name") is { } name && name.Text.Any(char.IsAsciiLetterLower) && name.Text is not "serialVersionUID" ? At(name, "Java writes constants in UPPER_CASE.") : null;
}
