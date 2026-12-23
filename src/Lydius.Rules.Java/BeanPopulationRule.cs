using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>BeanUtils.populate(bean, request.getParameterMap())</c>: the caller can set any property, also of the class
/// loader.
/// </summary>
[LydiusRule(
    "java/bean-population",
    FindingKind.Sast,
    "Bean filled with whatever the request has",
    Severity.High,
    "BeanUtils.populate(bean, request.getParameterMap()): the caller can set any property, also of the class loader.",
    HelpUri = "https://cwe.mitre.org/data/definitions/915.html",
    Group = "Injection")]
public sealed class BeanPopulationRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "populate" && J.Receiver(node)?.Text.EndsWith("BeanUtils", StringComparison.Ordinal) == true && J.Arg(node, 1) is { } values && (J.Name(values) == "getParameterMap" || J.VariableOf(values)?.Value is { } given && J.Name(given) == "getParameterMap" || J.VariableOf(values) is { IsParameter: true }) ? At(node, "The caller can set any property (CWE-915). Copy the ones you expect.") : null;
}
