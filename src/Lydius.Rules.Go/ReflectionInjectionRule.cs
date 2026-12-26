using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// reflect's MethodByName and FieldByName, and symbols of plugins, with a name from the request.
/// </summary>
[LydiusRule(
    "go/reflection-injection",
    FindingKind.Sast,
    "Method or field chosen by the request",
    Severity.High,
    "reflect's MethodByName and FieldByName, and symbols of plugins, with a name from the request.",
    HelpUri = "https://cwe.mitre.org/data/definitions/470.html",
    Group = "Injection")]
public sealed class ReflectionInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Name(node) is "MethodByName" or "FieldByName" or "Lookup" && G.Args(node) is [{ } name] && RequestData.IsIn(name) && !RequestData.IsChecked(node, name)
            && (node.Tree.Imports.Values.Contains("reflect") || node.Tree.Imports.Values.Contains("plugin"))
            ? At(node, "The request can reach any exported member (CWE-470). Choose it from a map of allowed names.") : null;
}
