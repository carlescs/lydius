using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Programs started by name only (<c>Process.Start("git")</c>), which the system looks for in the folders of
/// <c>PATH</c>: an attacker who can write to one of them runs their own.
/// </summary>
[LydiusRule(
    "csharp/command-from-path",
    FindingKind.Sast,
    "Program found through PATH",
    Severity.Low,
    "Programs started by name only (Process.Start(\"git\")), which the system looks for in the folders of PATH: an attacker who can write to one of them runs their own.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4036",
    Group = "Security configuration",
    IsSecurityHotspot = true,
    EnabledByDefault = false)]
public sealed class CommandFromPathRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(node, model, ct) is { Name: "Start" } call && call.ContainingType?.Is("System.Diagnostics.Process") == true
            && node.ArgumentList.Arguments.FirstOrDefault()?.Expression is { } program
            && model.GetConstantValue(program, ct) is { HasValue: true, Value: string { Length: > 0 } name } && !name.Contains('/') && !name.Contains('\\') && !name.Contains(':')
            ? At(node, $"\"{name}\" is looked up in PATH. Make sure its folders are only writable by administrators, or give the full path.")
            : null;
}
