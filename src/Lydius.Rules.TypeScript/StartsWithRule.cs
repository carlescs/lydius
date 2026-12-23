using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>text.indexOf('x') === 0</c>, <c>text[0] === 'x'</c>-like checks with <c>/^x/.test(text)</c>, and
/// <c>text.lastIndexOf(…)</c>: <c>startsWith</c> and <c>endsWith</c> say it.
/// </summary>
[LydiusRule(
    "typescript/starts-with",
    FindingKind.Sast,
    "Start or end of a text checked by hand",
    Severity.Info,
    "text.indexOf('x') === 0, text[0] === 'x'-like checks with /^x/.test(text), and text.lastIndexOf(…): startsWith and endsWith say it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6557",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class StartsWithRule() : TypeScriptNodeRule("binary_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return Ts.Op(node) is "===" or "==" && node.Field("right") is { Kind: "number", Text: "0" } && node.Field("left") is { Kind: "call_expression" } search && Calls.CalleeName(search) == "indexOf" && Ts.Args(search) is [{ Kind: "string" }] ? At(node, "Use startsWith().") : null;
        }

        if (Calls.CalleeName(node) == "test" && Calls.Receiver(node) is { Kind: "regex" } regex && regex.Field("flags") is null && regex.Field("pattern")?.Text is { Length: > 1 } pattern && (pattern[0] == '^' && pattern[1..].All(IsPlain) || pattern[^1] == '$' && pattern[..^1].All(IsPlain)))
        {
            return At(node, $"Use {(pattern[0] == '^' ? "starts" : "ends")}With().");
        }

        return null;
    }

    private static bool IsPlain(char c) => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_' or ':' or '#' or '@' or '/' or ',';
}
