using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions and methods whose name has an underscore in the middle or starts with a capital letter (components and
/// constructors are left out).
/// </summary>
[LydiusRule(
    "typescript/function-naming",
    FindingKind.Sast,
    "Function or method not in camelCase",
    Severity.Low,
    "Functions and methods whose name has an underscore in the middle or starts with a capital letter (components and constructors are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-100",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FunctionNamingRule() : TypeScriptNodeRule("function_declaration", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name") is { Kind: "identifier" or "property_identifier" } name && name.Text.Trim('_', '$') is { Length: > 0 } text && (text.Contains('_', StringComparison.Ordinal) || node.Kind == "method_definition" && char.IsAsciiLetterUpper(text[0]) || node.Kind == "function_declaration" && char.IsAsciiLetterUpper(text[0]) && !node.Descendants().Any(d => d.Kind is "jsx_element" or "jsx_self_closing_element" or "this"))
            ? At(name, $"Write {name.Text} in camelCase, as the rest of the code.")
            : null;
}
