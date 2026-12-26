using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// exec.Command with an argument from the request that can start with a dash and so become an option.
/// </summary>
[LydiusRule(
    "go/argument-injection",
    FindingKind.Sast,
    "Argument from the request",
    Severity.Medium,
    "exec.Command with an argument from the request that can start with a dash and so become an option.",
    HelpUri = "https://cwe.mitre.org/data/definitions/88.html",
    Group = "Injection")]
public sealed class ArgumentInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var command = Commands.Of(node);
        if (command.Count < 2 || Commands.ShellText(command) is not null)
        {
            return null;
        }

        var values = command.Skip(1).TakeWhile(a => G.Text(a) != "--").ToList();
        return values.Find(v => G.Unwrap(v).Kind != "binary_expression" && RequestData.IsIn(v)) is { } value && !RequestData.IsChecked(node, value)
            ? At(node, $"{value.Text} can start with a dash and become an option (CWE-88). Put \"--\" before it, or check it.") : null;
    }
}
