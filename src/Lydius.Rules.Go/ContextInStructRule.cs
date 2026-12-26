using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Fields of type context.Context: each call should bring its own.
/// </summary>
[LydiusRule(
    "go/context-in-struct",
    FindingKind.Sast,
    "Context in a struct",
    Severity.Info,
    "Fields of type context.Context: each call should bring its own.",
    HelpUri = "https://go.dev/blog/context-and-structs",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ContextInStructRule() : GoNodeRule("field_declaration")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("type") is { } type && node.Tree.Resolve(type) == "context.Context" && node.Fields("name").Any()
            ? At(node, "One stored context hides whose deadline applies. Give each method a ctx parameter.") : null;
}
