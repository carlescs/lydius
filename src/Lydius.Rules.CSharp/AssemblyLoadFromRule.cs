using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Assembly.LoadFrom</c>, <c>LoadFile</c> and <c>LoadWithPartialName</c>: the same assembly can be loaded twice,
/// or another version than expected.
/// </summary>
[LydiusRule(
    "csharp/assembly-load-from",
    FindingKind.Sast,
    "Assembly loaded by path or partial name",
    Severity.Low,
    "Assembly.LoadFrom, LoadFile and LoadWithPartialName: the same assembly can be loaded twice, or another version than expected.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3885",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class AssemblyLoadFromRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(node, model, ct) is { Name: "LoadFrom" or "LoadFile" or "LoadWithPartialName" } call && call.ContainingType?.Is("System.Reflection.Assembly") == true
            ? At(node, "This can load the assembly twice, or another version. Use Assembly.Load, or an AssemblyLoadContext.")
            : null;
}
