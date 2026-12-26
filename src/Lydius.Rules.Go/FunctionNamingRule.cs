using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions and methods with an underscore in their name.
/// </summary>
[LydiusRule(
    "go/function-naming",
    FindingKind.Sast,
    "Function name with underscores",
    Severity.Low,
    "Functions and methods with an underscore in their name.",
    HelpUri = "https://go.dev/doc/effective_go#mixed-caps",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class FunctionNamingRule() : GoNodeRule("function_declaration", "method_declaration")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("name") is { } name && name.Text.Trim('_').Contains('_', StringComparison.Ordinal) && !(node.Tree.IsTest && Special().IsMatch(name.Text)) && !node.Tree.Nodes("comment").Any(c => c.Text.StartsWith("//export ", StringComparison.Ordinal) && c.EndLine == node.StartLine - 1)
            ? At(name, "Go writes names in mixedCaps, without underscores.") : null;

    [GeneratedRegex("^(?:Test|Benchmark|Example|Fuzz)", RegexOptions.CultureInvariant)]
    private static partial Regex Special();
}
