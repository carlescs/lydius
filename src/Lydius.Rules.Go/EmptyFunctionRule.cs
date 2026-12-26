using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions with nothing in them, not even a comment. Methods are left out, because a type often needs an empty one
/// to fit an interface, and so are files built for some systems only.
/// </summary>
[LydiusRule(
    "go/empty-function",
    FindingKind.Sast,
    "Empty function",
    Severity.Low,
    "Functions with nothing in them, not even a comment.",
    HelpUri = "https://go.dev/doc/effective_go#functions",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyFunctionRule() : GoNodeRule("function_declaration")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("body") is { } body && !body.NamedChildren.Any() && node.Field("name")?.Text is not ("main" or "_") && !IsForOnePlatform(node.Tree) ? At(node.Field("name")!, "Say in a comment why this does nothing, or remove it.") : null;

    private static readonly string[] Platforms = ["_windows.go", "_linux.go", "_darwin.go", "_unix.go", "_other.go", "_stub.go"];

    /// <summary>Files that are only built for some systems or tags: the function does its work in another file.</summary>
    private static bool IsForOnePlatform(GoSyntaxTree tree) => Platforms.Any(p => tree.FilePath.EndsWith(p, StringComparison.Ordinal)) || tree.Nodes("comment").Any(c => c.Text.StartsWith("//go:build ", StringComparison.Ordinal));
}
