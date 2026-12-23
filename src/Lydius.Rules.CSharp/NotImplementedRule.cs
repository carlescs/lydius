using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>throw new NotImplementedException()</c>: code that is still to be written.
/// </summary>
[LydiusRule(
    "csharp/not-implemented",
    FindingKind.Sast,
    "Not implemented yet",
    Severity.Info,
    "throw new NotImplementedException(): code that is still to be written.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3717",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NotImplementedRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ThrowStatementSyntax or ThrowExpressionSyntax && model.GetTypeInfo(node, ct).Type?.Name == "NotImplementedException" ? At(node, "This is still to be written. Implement it, or throw NotSupportedException if it never will be.") : null;
}
