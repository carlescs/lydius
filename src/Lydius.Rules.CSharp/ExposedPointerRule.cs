using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public and protected fields of the type <c>IntPtr</c>, <c>nint</c> or a pointer that are not <c>readonly</c>.
/// </summary>
[LydiusRule(
    "csharp/exposed-pointer",
    FindingKind.Sast,
    "Pointer that others can change",
    Severity.Medium,
    "Public and protected fields of the type IntPtr, nint or a pointer that are not readonly.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4000",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ExposedPointerRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        (node.Has(SyntaxKind.PublicKeyword) || node.Has(SyntaxKind.ProtectedKeyword)) && !node.Has(SyntaxKind.ReadOnlyKeyword) && !node.Has(SyntaxKind.ConstKeyword) && node.Parent is ClassDeclarationSyntax && (node.Declaration.Type is PointerTypeSyntax || node.Declaration.Type.ToString() is "IntPtr" or "UIntPtr" or "nint" or "nuint" or "System.IntPtr") ? At(node, "Others can make it point anywhere. Make it private, or use a SafeHandle.") : null;
}
