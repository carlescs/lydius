using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Struct types without a name nested in another type, which nothing else can name.
/// </summary>
[LydiusRule(
    "go/anonymous-struct",
    FindingKind.Sast,
    "Struct type written inside another",
    Severity.Info,
    "Struct types without a name nested in another type, which nothing else can name.",
    HelpUri = "https://go.dev/doc/effective_go#composite_literals",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AnonymousStructRule() : GoNodeRule("struct_type")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.Ancestors().TakeWhile(a => a.Kind is not ("type_spec" or "block" or "source_file")).Any(a => a.Kind == "struct_type") && node.Descendants("field_declaration").Count() > 1
            ? At(node, "Give this struct a name, so that values of it can be made and passed.") : null;
}
