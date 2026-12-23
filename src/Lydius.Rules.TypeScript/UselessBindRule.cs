using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>.bind(this)</c> on arrow functions, and on functions without <c>this</c>.
/// </summary>
[LydiusRule(
    "typescript/useless-bind",
    FindingKind.Sast,
    "bind on a function that does not use this",
    Severity.Info,
    ".bind(this) on arrow functions, and on functions without this.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6637",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessBindRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "bind" && Ts.Args(node).Count == 1 && Calls.Receiver(node) is { } target && Ts.Inner(target) is { } function && (function.Kind == "arrow_function" || function.Kind == "function_expression" && !Ts.Own(function).Any(n => n.Kind == "this") && !function.Descendants("arrow_function").Any(a => a.Descendants("this").Any()))
            ? At(node, "The function does not use this. Remove bind.")
            : null;
}
