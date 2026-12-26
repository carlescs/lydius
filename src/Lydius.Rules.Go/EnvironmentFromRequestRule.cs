using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// os.Setenv and exec.Cmd's Env with text from the request, which can change how programs load and run.
/// </summary>
[LydiusRule(
    "go/environment-from-request",
    FindingKind.Sast,
    "Environment variable from the request",
    Severity.Medium,
    "os.Setenv and exec.Cmd's Env with text from the request, which can change how programs load and run.",
    HelpUri = "https://cwe.mitre.org/data/definitions/454.html",
    Group = "Injection")]
public sealed class EnvironmentFromRequestRule() : GoNodeRule("call_expression", "assignment_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "call_expression")
        {
            return G.Calls(node, "os.Setenv") && G.Args(node).FirstOrDefault(a => RequestData.IsIn(a)) is { } value && !RequestData.IsChecked(node, value) ? At(node, Message) : null;
        }

        return G.AssignedField(node, "os/exec.Cmd", "Env", isUnique: true) is { } environment && node.Tree.Imports.Values.Contains("os/exec") && RequestData.IsIn(environment) && !RequestData.IsChecked(node, environment)
            ? At(node, Message) : null;
    }

    private const string Message = "Variables such as PATH and LD_PRELOAD change what programs do (CWE-454). Give the value as an argument, or check it.";
}
