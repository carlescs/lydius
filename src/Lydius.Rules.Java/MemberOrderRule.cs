using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields after constructors, and constructors after methods.
/// </summary>
[LydiusRule(
    "java/member-order",
    FindingKind.Sast,
    "Members in an unusual order",
    Severity.Info,
    "Fields after constructors, and constructors after methods.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1213",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MemberOrderRule() : JavaNodeRule("field_declaration", "constructor_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Parent is { Kind: "class_body" } body && body.NamedChildren.TakeWhile(c => !c.Equals(node)).Any(c => c.Kind == "method_declaration" || node.Kind == "field_declaration" && c.Kind == "constructor_declaration"))
        {
            return At(node, node.Kind == "field_declaration" ? "Readers look for fields at the top." : "Readers look for constructors before the methods.");
        }

        return null;
    }
}
