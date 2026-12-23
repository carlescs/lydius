using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Finalizers that do nothing: each object still waits in the finalizer queue and lives longer.
/// </summary>
[LydiusRule(
    "csharp/empty-finalizer",
    FindingKind.Sast,
    "Empty finalizer",
    Severity.Low,
    "Finalizers that do nothing: each object still waits in the finalizer queue and lives longer.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3880",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class EmptyFinalizerRule : CSharpNodeRule<DestructorDeclarationSyntax>
{
    protected override RuleMatch? Check(DestructorDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Body is { Statements.Count: 0 } ? At(node, node.Identifier, "This does nothing, but keeps every object alive longer. Remove it.") : null;
}
