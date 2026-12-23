using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Instance methods, properties and constructors that assign a static field of their class: all instances and threads
/// share it.
/// </summary>
[LydiusRule(
    "csharp/static-written-by-instance",
    FindingKind.Sast,
    "Static field written by an instance",
    Severity.Medium,
    "Instance methods, properties and constructors that assign a static field of their class: all instances and threads share it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2696",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class StaticWrittenByInstanceRule : CSharpNodeRule<IdentifierNameSyntax>
{
    protected override RuleMatch? Check(IdentifierNameSyntax node, SemanticModel model, CancellationToken ct)
    {
        var member = Facts.IsWritten(node) ? node.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault() : null;
        if (member is not (BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax) || member.Has(SyntaxKind.StaticKeyword)
            || node.Ancestors().Any(a => a is LockStatementSyntax) || model.GetSymbolInfo(node, ct).Symbol is not IFieldSymbol { IsStatic: true } field
            || field.GetAttributes().Any(a => a.AttributeClass?.Name == "ThreadStaticAttribute") || !SymbolEqualityComparer.Default.Equals(field.ContainingType, model.GetDeclaredSymbol(member.Parent!, ct)))
        {
            return null;
        }

        return node.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } && Facts.Method(call, model, ct)?.ContainingType.Name is "Interlocked" or "Volatile" or "LazyInitializer"
            ? null
            : At(node.Parent!, $"All instances share {field.Name}, so two of them can overwrite each other's value. Make it an instance field, or write it from a synchronized static method.");
    }
}
