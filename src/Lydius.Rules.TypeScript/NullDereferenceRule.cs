using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Members read where the condition just said the value is <c>null</c> or <c>undefined</c>: <c>a === null &amp;&amp;
/// a.b</c>.
/// </summary>
[LydiusRule(
    "typescript/null-dereference",
    FindingKind.Sast,
    "Member read from null",
    Severity.Medium,
    "Members read where the condition just said the value is null or undefined: a === null && a.b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2259",
    Group = "Reliability")]
public sealed class NullDereferenceRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Op(node) is not ("&&" or "||") || node.Field("left") is not { } left || Ts.Inner(left) is not { Kind: "binary_expression" } check || node.Field("right") is not { } right)
        {
            return null;
        }

        var isNull = Ts.Op(node) == "&&" ? Ts.Op(check) is "===" or "==" : Ts.Op(check) is "!==" or "!=";
        if (!isNull || check.Field("left") is not { Kind: "identifier" or "member_expression" } value || check.Field("right") is not { } other || !Ts.IsNullish(other) || Ts.Inner(right) is { Kind: "binary_expression" } more && Ts.Op(more) is "||" && Ts.Op(node) == "&&")
        {
            return null;
        }

        var read = right.Descendants("member_expression").Append(right).FirstOrDefault(m => m.Kind == "member_expression" && Ts.Same(m.Field("object"), value) && m.Field("optional_chain") is null);
        return read is not null && !right.Descendants("assignment_expression").Any() ? At(read, $"{value.Text} is {other.Text} here, so this throws. Turn the check round.") : null;
    }
}
