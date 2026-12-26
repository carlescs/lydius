using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// exec.Command with a program without its folder, which runs the first one that PATH finds.
/// </summary>
[LydiusRule(
    "go/command-from-path",
    FindingKind.Sast,
    "Program found through PATH",
    Severity.Low,
    "exec.Command with a program without its folder, which runs the first one that PATH finds.",
    HelpUri = "https://cwe.mitre.org/data/definitions/426.html",
    Group = "Security configuration",
    IsSecurityHotspot = true,
    EnabledByDefault = false)]
public sealed class CommandFromPathRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        Commands.Of(node) is [{ } program, ..] && GoSyntaxTree.StringValue(program) is { Length: > 0 } name && !name.Contains('/', StringComparison.Ordinal) && !name.Contains('\\', StringComparison.Ordinal)
            ? At(node, $"Whoever can write to a folder in PATH chooses which {name} runs (CWE-426). Write the program's full path.") : null;
}
