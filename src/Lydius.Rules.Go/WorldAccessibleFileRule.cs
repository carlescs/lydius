using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files and folders made or changed with write permission for every user (0666, 0777). Read permission (0644, 0755)
/// is what Go programs commonly use and is not reported, nor is a folder with the sticky bit.
/// </summary>
[LydiusRule(
    "go/world-accessible-file",
    FindingKind.Sast,
    "File that everyone can change",
    Severity.Medium,
    "Files and folders made or changed with write permission for every user (0666, 0777).",
    HelpUri = "https://cwe.mitre.org/data/definitions/732.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class WorldAccessibleFileRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var mode = G.Called(node) switch
        {
            "os.OpenFile" or "os.WriteFile" or "io/ioutil.WriteFile" => G.Arg(node, 2),
            "os.Mkdir" or "os.MkdirAll" or "os.Chmod" => G.Arg(node, 1),
            _ => null,
        };
        if (G.Integer(mode) is not { } bits || (bits & 2) == 0 || (bits & 512) != 0)
        {
            return null;
        }

        var better = G.Name(node).StartsWith("Mkdir", StringComparison.Ordinal) ? "0o750" : "0o600 or 0o640";
        return At(node, $"Every user of the machine can write to this (CWE-732). Use {better}.");
    }
}
