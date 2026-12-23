using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>// eslint-disable-next-line</c> that names no rule: it also hides the next mistake.
/// </summary>
[LydiusRule(
    "typescript/blanket-eslint-disable",
    FindingKind.Sast,
    "eslint-disable without the rules",
    Severity.Info,
    "// eslint-disable-next-line that names no rule: it also hides the next mistake.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7724",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed partial class BlanketEslintDisableRule() : TypeScriptNodeRule("comment")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Blanket().IsMatch(node.Text) ? At(node, "It also hides the next mistake. Name the rules.") : null;

    [GeneratedRegex(@"^(?://|/\*)\s*eslint-disable(?:-next-line|-line)?\s*(?:--.*)?(?:\*/)?$", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Blanket();
}
