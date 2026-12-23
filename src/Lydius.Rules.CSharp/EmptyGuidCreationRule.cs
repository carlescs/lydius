using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>new Guid()</c> gives the empty GUID, not a new one.
/// </summary>
[LydiusRule(
    "csharp/empty-guid-creation",
    FindingKind.Sast,
    "new Guid() instead of a new GUID",
    Severity.Low,
    "new Guid() gives the empty GUID, not a new one.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4581",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class EmptyGuidCreationRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList is { Arguments.Count: 0 } && Facts.Is(model.GetTypeInfo(node, ct).Type, "System.Guid") ? At(node, "This is the empty GUID. Write Guid.NewGuid() for a new one, or Guid.Empty.") : null;
}
