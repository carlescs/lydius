using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Fields of an <c>HttpServlet</c> or <c>@Stateless</c> bean that methods assign: all requests share them.
/// </summary>
[LydiusRule(
    "java/mutable-servlet-field",
    FindingKind.Sast,
    "Field that changes in a servlet",
    Severity.High,
    "Fields of an HttpServlet or @Stateless bean that methods assign: all requests share them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2226",
    Group = "Reliability")]
public sealed class MutableServletFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !J.Has(node, "static") && !J.Has(node, "final") && !J.Has(node, "volatile") && J.Annotations(node).FirstOrDefault() is null && J.Owner(node) is { Kind: "class_declaration" } type && (J.Superclass(type) is { } parent && J.Simple(parent) is "HttpServlet" or "GenericServlet" || J.Annotation(type, "Stateless") is not null) && node.Field("declarator")?.Field("name") is { } name
            && type.Descendants("identifier").Any(i => i.Text == name.Text && J.IsWritten(i) && J.VariableOf(i.Parent is { Kind: "field_access" } access ? access : i) is { IsField: true } && J.Method(i) is { Kind: "method_declaration" } method && method.Field("name")?.Text is not "init")
            ? At(name, $"All requests share this object, so they overwrite each other's {name.Text}. Use a local variable.") : null;
}
