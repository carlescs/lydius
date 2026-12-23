using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>A.this.b</c> directly in class <c>A</c>.
/// </summary>
[LydiusRule(
    "java/redundant-qualified-this",
    FindingKind.Sast,
    "Class name before this for nothing",
    Severity.Info,
    "A.this.b directly in class A.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9434",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class RedundantQualifiedThisRule() : JavaNodeRule("this")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { } parent && node.Tree.Text[Math.Max(0, node.StartIndex - 1)..node.StartIndex] == "." && node.Ancestors().FirstOrDefault(a => a.Kind is "class_declaration" or "object_creation_expression" && a.NamedChildren.Any(c => c.Kind == "class_body")) is { Kind: "class_declaration" } type && parent.Text.StartsWith($"{type.Field("name")!.Text}.this", StringComparison.Ordinal) ? At(node, "this is enough here.") : null;
}
