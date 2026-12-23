using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>GC.Collect()</c>: it stops every thread, promotes objects that were about to die, and rarely frees memory
/// sooner.
/// </summary>
[LydiusRule(
    "csharp/gc-collect",
    FindingKind.Sast,
    "Garbage collection forced",
    Severity.Low,
    "GC.Collect(): it stops every thread, promotes objects that were about to die, and rarely frees memory sooner.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1215",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class GcCollectRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(node, model, ct) is { Name: "Collect" } call && call.ContainingType?.Is("System.GC") == true && !Facts.IsInTest(node)
            ? At(node, "Leave collections to the runtime, which knows when memory is needed.")
            : null;
}
