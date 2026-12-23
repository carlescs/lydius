using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Strings that go on in the next line with <c>\</c>: a space after it breaks them.
/// </summary>
[LydiusRule(
    "typescript/multiline-string",
    FindingKind.Sast,
    "String continued with a backslash",
    Severity.Low,
    "Strings that go on in the next line with \\: a space after it breaks them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1516",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MultilineStringRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.EndLine > node.StartLine && node.Text.Contains("\\\n", StringComparison.Ordinal) ? At(node, "Use a template literal, or join two strings.") : null;
}
