using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files created in the shared temporary folder under a fixed name, instead of with os.CreateTemp.
/// </summary>
[LydiusRule(
    "go/insecure-temp-file",
    FindingKind.Sast,
    "Temporary file with a name others can guess",
    Severity.Medium,
    "Files created in the shared temporary folder under a fixed name, instead of with os.CreateTemp.",
    HelpUri = "https://cwe.mitre.org/data/definitions/377.html",
    Group = "Security configuration")]
public sealed class InsecureTempFileRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Called(node) is { } called && TempFiles.IsCreation(called) && G.Arg(node, 0) is { } path && TempFiles.IsShared(path)
            ? At(node, "Another user can put a file or a link there first (CWE-377). Use os.CreateTemp or os.MkdirTemp, which pick a free name.") : null;
}
