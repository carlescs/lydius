using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'Hello ${name}'</c> in quotes is printed as it is.
/// </summary>
[LydiusRule(
    "typescript/template-in-plain-string",
    FindingKind.Sast,
    "Placeholder in a string without backticks",
    Severity.Low,
    "'Hello ${name}' in quotes is printed as it is.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3786",
    Group = "Reliability")]
public sealed class TemplateInPlainStringRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren is { } parts && parts.Any(c => c.Kind == "string_fragment" && Placeholder(c.Text) is { } name && Ts.Count(node.Tree, name) > 0) && node.Parent is not { Kind: "import_statement" or "literal_type" } ? At(node, "Only strings in backticks fill in ${…}. Use backticks.") : null;

    private static string? Placeholder(string text) => Regex.Match(text, @"\$\{([A-Za-z_$][\w$]*)[^{}]*\}", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match ? match.Groups[1].Value : null;
}
