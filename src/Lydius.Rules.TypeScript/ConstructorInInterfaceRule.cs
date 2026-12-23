using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>constructor(): T</c> in an interface is a method of that name; <c>new(): T</c> in a class is one too.
/// </summary>
[LydiusRule(
    "typescript/constructor-in-interface",
    FindingKind.Sast,
    "constructor in an interface, or new in a class",
    Severity.Medium,
    "constructor(): T in an interface is a method of that name; new(): T in a class is one too.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4124",
    Group = "Reliability")]
public sealed class ConstructorInInterfaceRule() : TypeScriptNodeRule("method_signature", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name")?.Text is { } name && (node.Kind == "method_signature" && name == "constructor" && node.Parent?.Kind is "interface_body" or "object_type" || name == "new" && node.Parent?.Parent?.Kind == "class_declaration"))
        {
            return At(node, name == "new" ? "This declares a method called new. Write constructor." : "This declares a method called constructor. Write new(…).");
        }

        return null;
    }
}
