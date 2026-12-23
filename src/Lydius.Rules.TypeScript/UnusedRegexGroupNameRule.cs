using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Regexes with named groups in files that read the groups by number, and never mention the name.
/// </summary>
[LydiusRule(
    "typescript/unused-regex-group-name",
    FindingKind.Sast,
    "Named group that is not used by its name",
    Severity.Info,
    "Regexes with named groups in files that read the groups by number, and never mention the name.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5860",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class UnusedRegexGroupNameRule() : TypeScriptNodeRule("regex")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Pattern(node) is { } pattern && pattern.Contains("(?<", StringComparison.Ordinal) && RegexLint.Groups(pattern) is { Names.Count: > 0 } groups && node.Parent is { Kind: "member_expression" or "variable_declarator" or "arguments" } && !node.Tree.Nodes("identifier", "property_identifier", "shorthand_property_identifier_pattern", "string").Any(i => i.Text is "groups" || groups.Names.Contains(i.Text.Trim('\'', '"')))
            && !node.Tree.Nodes("string", "template_string").Any(s => s.Text.Contains("$<", StringComparison.Ordinal)) && !pattern.Contains("\\k<", StringComparison.Ordinal) && node.Tree.Nodes("subscript_expression").Any(s => s.Field("index") is { Kind: "number", Text: not "0" })
            ? At(node, $"Nothing uses the name {groups.Names[0]}. Read match.groups.{groups.Names[0]}, or leave the name out.")
            : null;
}
