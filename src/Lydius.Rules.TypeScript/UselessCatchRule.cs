using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>catch (error) { throw error; }</c> without anything else.
/// </summary>
[LydiusRule(
    "typescript/useless-catch",
    FindingKind.Sast,
    "catch that only throws again",
    Severity.Low,
    "catch (error) { throw error; } without anything else.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2737",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessCatchRule() : TypeScriptNodeRule("catch_clause")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("parameter") is { Kind: "identifier" } error && node.Field("body") is { } body && Ts.Statements(body) is [{ Kind: "throw_statement" } only] && only.NamedChildren.FirstOrDefault()?.Text == error.Text ? At(node, "This does the same as no catch. Remove it, or add what is known here.") : null;
}
