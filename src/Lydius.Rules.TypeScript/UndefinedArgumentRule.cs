using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>f(a, undefined)</c>: leaving it out says the same.
/// </summary>
[LydiusRule(
    "typescript/undefined-argument",
    FindingKind.Sast,
    "undefined passed as the last argument",
    Severity.Info,
    "f(a, undefined): leaving it out says the same.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4623",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UndefinedArgumentRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Args(node) is [.., { } last] && Ts.IsNullish(last) && last.Text == "undefined" && node.Field("function") is { Kind: "identifier" } name && node.Tree.Nodes("function_declaration").FirstOrDefault(f => f.Field("name")?.Text == name.Text) is { } function && Ts.Parameters(function).ElementAtOrDefault(Ts.Args(node).Count - 1) is { } parameter
            && (parameter.Kind is "optional_parameter" or "assignment_pattern" || parameter.Field("value") is not null)
            ? At(last, "Leave it out; the parameter is optional.")
            : null;
}
