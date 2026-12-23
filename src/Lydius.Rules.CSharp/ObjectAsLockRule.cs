using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>private readonly object gate = new();</c> that is only locked on: <c>System.Threading.Lock</c> (.NET 9) is
/// faster and cannot be used for anything else.
/// </summary>
[LydiusRule(
    "csharp/object-as-lock",
    FindingKind.Sast,
    "object used as a lock",
    Severity.Info,
    "private readonly object gate = new(); that is only locked on: System.Threading.Lock (.NET 9) is faster and cannot be used for anything else.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-9422",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ObjectAsLockRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Declaration.Type.ToString() is "object" or "Object" && Facts.IsPrivate(node) && node.Declaration.Variables is [{ Initializer: not null } variable] && node.Parent is TypeDeclarationSyntax type && variable.Identifier.ValueText is var name && type.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == name).ToList() is { Count: > 0 } uses && uses.TrueForAll(u => (u.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access ? access.Parent : u.Parent) is LockStatementSyntax) ? At(node, variable.Identifier, "From .NET 9 on, use System.Threading.Lock.") : null;
}
