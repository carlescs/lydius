using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Interfaces with one method whose name does not end in -er, as io.Reader does.
/// </summary>
[LydiusRule(
    "go/interface-naming",
    FindingKind.Sast,
    "Interface not named after its method",
    Severity.Info,
    "Interfaces with one method whose name does not end in -er, as io.Reader does.",
    HelpUri = "https://go.dev/doc/effective_go#interface-names",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class InterfaceNamingRule() : GoNodeRule("type_spec")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("type") is { Kind: "interface_type" } type && type.NamedChildren.Where(c => c.Kind != "comment").ToList() is [{ Kind: "method_elem" } method] && node.Field("name") is { } name && !name.Text.EndsWith('r')
            ? At(name, $"Name an interface with one method after it, such as {method.Field("name")?.Text}er.") : null;
}
