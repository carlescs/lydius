using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>getByText(/a/g)</c>: a regex with <c>g</c> goes on from its last match, so every other call fails.
/// </summary>
[LydiusRule(
    "typescript/global-regex-in-query",
    FindingKind.Sast,
    "Regex with the g flag in a query",
    Severity.Medium,
    "getByText(/a/g): a regex with g goes on from its last match, so every other call fails.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8981",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class GlobalRegexInQueryRule() : TypeScriptNodeRule("regex")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("flags")?.Text.Contains('g', StringComparison.Ordinal) == true && node.Parent is { Kind: "arguments" or "pair" } && node.Ancestors().FirstOrDefault(a => a.Kind == "call_expression") is { } call && Calls.CalleeName(call) is { } name && Queries.Any(q => name.StartsWith(q, StringComparison.Ordinal)) ? At(node, "With g, the regex goes on from its last match. Leave the flag out.") : null;

    private static readonly string[] Queries = ["getBy", "getAllBy", "queryBy", "queryAllBy", "findBy", "findAllBy"];
}
