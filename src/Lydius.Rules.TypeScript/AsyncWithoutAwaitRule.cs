using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>async</c> functions without <c>await</c>.
/// </summary>
[LydiusRule(
    "typescript/async-without-await",
    FindingKind.Sast,
    "async function that never waits",
    Severity.Info,
    "async functions without await.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7503",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AsyncWithoutAwaitRule() : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsAsync(node) && node.Field("body") is { } body && !Ts.Own(body).Append(body).Any(n => n.Kind == "await_expression" || n.Kind == "for_in_statement" && n.Children.Any(c => c.Kind == "await")) && !(body.Kind == "statement_block" && Ts.Statements(body).Count == 0) ? At(node.Field("name") ?? node, "Nothing here waits. Leave async out.") : null;
}
