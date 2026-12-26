using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// exec.Command with a shell and a command built from values that are not constants, or with a program that the
/// request names.
/// </summary>
[LydiusRule(
    "go/command-injection",
    FindingKind.Sast,
    "Command injection",
    Severity.High,
    "exec.Command with a shell and a command built from values that are not constants, or with a program that the request names.",
    HelpUri = "https://cwe.mitre.org/data/definitions/78.html",
    Group = "Injection")]
public sealed class CommandInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var command = Commands.Of(node);
        if (command is not [{ } program, ..])
        {
            return null;
        }

        if (RequestData.IsIn(program) && !RequestData.IsChecked(node, program))
        {
            return At(node, "The request chooses the program (CWE-78). Look it up in a list of allowed programs.");
        }

        return Commands.ShellText(command) is { } text && !Strings.IsConstant(text)
            && (Strings.HowBuilt(text) is not null || RequestData.IsIn(text))
            ? At(node, "The shell runs whatever the value holds (CWE-78). Call the program itself, with each value as its own argument.") : null;
    }
}
