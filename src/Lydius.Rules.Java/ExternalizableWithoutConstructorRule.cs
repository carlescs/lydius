using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Externalizable</c> classes need a public constructor without parameters to be read.
/// </summary>
[LydiusRule(
    "java/externalizable-without-constructor",
    FindingKind.Sast,
    "Externalizable class without an empty constructor",
    Severity.Medium,
    "Externalizable classes need a public constructor without parameters to be read.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2060",
    Group = "Reliability")]
public sealed class ExternalizableWithoutConstructorRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Implements(node, "java.io.Externalizable") && J.Members(node).Where(m => m.Kind == "constructor_declaration").ToList() is { Count: > 0 } constructors && !constructors.Exists(c => J.Parameters(c).Count == 0 && J.Has(c, "public")) ? At(node.Field("name")!, "Reading it needs a public constructor without parameters. Add one.") : null;
}
