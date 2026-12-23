using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>interface F { (a: string): void }</c>, which is a function type.
/// </summary>
[LydiusRule(
    "typescript/function-type",
    FindingKind.Sast,
    "Interface with nothing but a call signature",
    Severity.Info,
    "interface F { (a: string): void }, which is a function type.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6598",
    Group = "Style",
    IsCodeSmell = true)]
public sealed class FunctionTypeRule() : TypeScriptNodeRule("interface_declaration", "object_type")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Members(node) is { } body && body.NamedChildren.ToList() is [{ Kind: "call_signature" }] && !node.NamedChildren.Any(c => c.Kind is "extends_type_clause" or "extends_clause"))
        {
            return At(node, "Write type F = (…) => ….");
        }

        return null;
    }

    private static TsNode? Members(TsNode node)
    {
        if (node.Kind == "interface_declaration")
        {
            return node.Field("body");
        }

        return node.Parent?.Kind is "type_alias_declaration" or "type_annotation" ? node : null;
    }
}
