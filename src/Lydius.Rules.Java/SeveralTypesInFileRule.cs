using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Files with more than one type at the top.
/// </summary>
[LydiusRule(
    "java/several-types-in-file",
    FindingKind.Sast,
    "Several classes in a file",
    Severity.Low,
    "Files with more than one type at the top.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1996",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeveralTypesInFileRule() : JavaNodeRule("class_declaration", "interface_declaration", "enum_declaration", "record_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "program" } file && file.NamedChildren.First(c => c.Kind is "class_declaration" or "interface_declaration" or "enum_declaration" or "record_declaration") is { } first && !first.Equals(node) ? At(node.Field("name")!, "Nobody looks for it here. Give it a file of its own.") : null;
}
