using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Private fields and methods (<c>private</c> or <c>#name</c>) that nothing in the class mentions (fields set by a
/// call are left out: the call may be what matters).
/// </summary>
[LydiusRule(
    "typescript/unused-private-member",
    FindingKind.Sast,
    "Private member never used",
    Severity.Low,
    "Private fields and methods (private or #name) that nothing in the class mentions (fields set by a call are left out: the call may be what matters).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1068",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedPrivateMemberRule() : TypeScriptNodeRule("public_field_definition", "field_definition", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("name") ?? node.Field("property")) is { } name && node.Parent is { Kind: "class_body" } body && (name.Kind == "private_property_identifier" || node.NamedChildren.Any(c => c.Kind == "accessibility_modifier" && c.Text == "private")) && name.Text != "constructor"
            && !node.NamedChildren.Any(c => c.Kind == "decorator") && !Ts.IsDecorated(node) && node.Field("value")?.Kind is not ("call_expression" or "new_expression" or "await_expression") && body.Text is var text && Occurrences(text, name.Text) == 1 && !text.Contains("this[", StringComparison.Ordinal) && !node.Tree.Text.Contains($"'{name.Text}'", StringComparison.Ordinal) && !node.Tree.Text.Contains($"['{name.Text}", StringComparison.Ordinal)
            ? At(name, $"Nothing uses {name.Text}. Remove it.")
            : null;

    private static int Occurrences(string text, string name) => Regex.Count(text, $@"(?<![\w$#]){Regex.Escape(name)}(?![\w$])", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
}
