using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>spawn('git')</c> and similar without an absolute path: a folder early in <c>PATH</c> can supply another
/// program.
/// </summary>
[LydiusRule(
    "typescript/command-from-path",
    FindingKind.Sast,
    "Command looked up in PATH",
    Severity.Low,
    "spawn('git') and similar without an absolute path: a folder early in PATH can supply another program.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4036",
    Group = "Security configuration",
    IsSecurityHotspot = true,
    EnabledByDefault = false)]
public sealed class CommandFromPathRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { } callee && node.Tree.Resolve(callee) is { Module: "child_process", Name: "exec" or "execSync" or "spawn" or "spawnSync" or "execFile" or "execFileSync" } && Ts.Args(node) is [var command, ..]
            && TsSyntaxTree.StringValue(command) is { Length: > 0 } text && text[0] is not ('/' or '.' or '~') && !text.Contains(":\\", StringComparison.Ordinal)
            ? At(command, "Whoever can change PATH chooses the program that runs. Use an absolute path, or make sure PATH is safe.")
            : null;
}
