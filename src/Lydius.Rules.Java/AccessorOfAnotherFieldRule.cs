using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>getName()</c> that returns a field other than the existing <c>name</c>, and <c>setName</c> that never writes
/// it.
/// </summary>
[LydiusRule(
    "java/accessor-of-another-field",
    FindingKind.Sast,
    "Getter or setter of another field",
    Severity.Medium,
    "getName() that returns a field other than the existing name, and setName that never writes it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4275",
    Group = "Reliability")]
public sealed class AccessorOfAnotherFieldRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("name")?.Text is not { Length: > 3 } name || name[..3] is not ("get" or "set") and var prefix && prefix is not ("get" or "set") || node.Field("body") is not { } body || J.Only(body) is not { } only)
        {
            return null;
        }

        var field = char.ToLowerInvariant(name[3]) + name[4..];
        var used = name[..3] == "get" && J.Parameters(node).Count == 0 && only.Kind == "return_statement" ? only.NamedChildren.FirstOrDefault()
            : name[..3] == "set" && J.Parameters(node).Count == 1 && J.Expression(only) is { Kind: "assignment_expression" } assignment ? assignment.Field("left") : null;
        return used is not null && Code.AssignedName(used) is { } actual && actual != field && J.VariableOf(used) is { IsField: true } && J.Variables(node.Tree)[field].Any(v => v.IsField && v.Declaration.Parent!.Equals(node.Parent))
            ? At(node.Field("name")!, $"This works on {actual}, though there is a field {field}.") : null;
    }
}
