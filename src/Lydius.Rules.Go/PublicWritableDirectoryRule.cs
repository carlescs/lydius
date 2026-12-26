using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files at a fixed path in /tmp, /var/tmp or /dev/shm, where every user can write.
/// </summary>
[LydiusRule(
    "go/public-writable-directory",
    FindingKind.Sast,
    "Shared temporary folder",
    Severity.Low,
    "Files at a fixed path in /tmp, /var/tmp or /dev/shm, where every user can write.",
    HelpUri = "https://cwe.mitre.org/data/definitions/377.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PublicWritableDirectoryRule() : GoNodeRule("interpreted_string_literal", "raw_string_literal")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        // lydius:allow csharp/public-writable-directory: the folders this rule looks for; nothing is written there.
        GoSyntaxTree.StringValue(node) is { } text && (text.StartsWith("/tmp/", StringComparison.Ordinal) || text.StartsWith("/var/tmp/", StringComparison.Ordinal) || text.StartsWith("/dev/shm/", StringComparison.Ordinal))
            && node.Parent is { Kind: "argument_list" } arguments && G.Called(arguments.Parent) is { } called && (called.StartsWith("os.", StringComparison.Ordinal) || called.StartsWith("io/ioutil.", StringComparison.Ordinal) || called == "path/filepath.Join") && !TempFiles.IsCreation(called)
            ? At(node, "Others can create or replace this file first (CWE-377). Use os.CreateTemp or os.MkdirTemp.") : null;
}
