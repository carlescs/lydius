using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.replace(/b/g, 'c')</c>, where <c>a.replaceAll('b', 'c')</c> says it.
/// </summary>
[LydiusRule(
    "typescript/global-replace",
    FindingKind.Sast,
    "Regular expression to replace plain text",
    Severity.Info,
    "a.replace(/b/g, 'c'), where a.replaceAll('b', 'c') says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7781",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed partial class GlobalReplaceRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "replace" && Ts.Args(node) is [{ Kind: "regex" } regex, _] && Plain().IsMatch(regex.Text) ? At(node, "Use replaceAll with the text.") : null;

    [GeneratedRegex(@"^/(?:[^\\\[\](){}.*+?^$|/]|\\[.*+?^$|/\\()\[\]{}])+/g$", RegexOptions.CultureInvariant)]
    private static partial Regex Plain();
}
