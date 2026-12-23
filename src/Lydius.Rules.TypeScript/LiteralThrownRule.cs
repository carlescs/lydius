using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>throw 'text'</c> and <c>throw { … }</c>: there is no stack trace, and <c>error.message</c> is missing.
/// </summary>
[LydiusRule(
    "typescript/literal-thrown",
    FindingKind.Sast,
    "Text or object thrown instead of an error",
    Severity.Medium,
    "throw 'text' and throw { … }: there is no stack trace, and error.message is missing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3696",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LiteralThrownRule() : TypeScriptNodeRule("throw_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { } value && (Ts.IsLiteral(value) || value.Kind is "template_string" or "object" or "array" || value.Kind == "binary_expression" && value.Descendants("string").Any()) ? At(node, "Throw new Error(…), which has a stack trace.") : null;
}
