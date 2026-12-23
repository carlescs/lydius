using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes, interfaces, enums and type aliases whose name starts with a small letter or has an underscore.
/// </summary>
[LydiusRule(
    "typescript/type-naming",
    FindingKind.Sast,
    "Class or type not in PascalCase",
    Severity.Low,
    "Classes, interfaces, enums and type aliases whose name starts with a small letter or has an underscore.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-101",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeNamingRule() : TypeScriptNodeRule("class_declaration", "abstract_class_declaration", "interface_declaration", "enum_declaration", "type_alias_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name") is { } name && (char.IsAsciiLetterLower(name.Text[0]) || name.Text.Trim('_').Contains('_', StringComparison.Ordinal)) ? At(name, $"Write {name.Text} in PascalCase, as other types.") : null;
}
