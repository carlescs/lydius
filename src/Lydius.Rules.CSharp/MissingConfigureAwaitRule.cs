using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Awaited tasks without <c>ConfigureAwait(false)</c>: libraries used from an application with a synchronization
/// context can deadlock.
/// </summary>
[LydiusRule(
    "csharp/missing-configure-await",
    FindingKind.Sast,
    "Await without ConfigureAwait",
    Severity.Low,
    "Awaited tasks without ConfigureAwait(false): libraries used from an application with a synchronization context can deadlock.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2007",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingConfigureAwaitRule : CSharpNodeRule<AwaitExpressionSyntax>
{
    protected override RuleMatch? Check(AwaitExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.TypeOf(node.Expression, model, ct) is { Name: "Task" or "ValueTask" } type && TypeRef.From(type)?.Namespace == "System.Threading.Tasks" && !Facts.IsInTest(node)
            ? At(node, "In a library, await with ConfigureAwait(false), so callers with a synchronization context do not deadlock.")
            : null;
}
