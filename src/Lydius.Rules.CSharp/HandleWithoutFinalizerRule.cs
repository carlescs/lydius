using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Disposable classes that keep an <c>IntPtr</c> they got from native code, without a finalizer: when nobody calls
/// <c>Dispose</c>, it leaks.
/// </summary>
[LydiusRule(
    "csharp/handle-without-finalizer",
    FindingKind.Sast,
    "Native handle without a finalizer",
    Severity.Low,
    "Disposable classes that keep an IntPtr they got from native code, without a finalizer: when nobody calls Dispose, it leaks.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4002",
    Group = "Resources",
    IsCodeSmell = true)]
public sealed class HandleWithoutFinalizerRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.BaseList?.Types.Any(t => t.Type.ToString() is "IDisposable" or "System.IDisposable") == true && !Facts.IsPartial(node) && !node.Members.OfType<DestructorDeclarationSyntax>().Any() && node.Members.OfType<FieldDeclarationSyntax>().FirstOrDefault(f => !f.Has(SyntaxKind.StaticKeyword) && f.Declaration.Type.ToString() is "IntPtr" or "nint" or "System.IntPtr") is { } field && node.Members.OfType<MethodDeclarationSyntax>().Any(m => m.Has(SyntaxKind.ExternKeyword)) ? At(field, "When nobody calls Dispose, this leaks. Use a SafeHandle, or add a finalizer.") : null;
}
