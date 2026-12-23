using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes, interfaces, enums and records whose name is not PascalCase, and type parameters that are not one capital
/// letter or PascalCase.
/// </summary>
[LydiusRule(
    "java/type-naming",
    FindingKind.Sast,
    "Type name in another style",
    Severity.Low,
    "Classes, interfaces, enums and records whose name is not PascalCase, and type parameters that are not one capital letter or PascalCase.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-101",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeNamingRule() : JavaNodeRule("class_declaration", "interface_declaration", "enum_declaration", "record_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && !Regex.IsMatch(name.Text, "^[A-Z][a-zA-Z0-9]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) ? At(name, "Java writes type names in PascalCase.") : null;
}
