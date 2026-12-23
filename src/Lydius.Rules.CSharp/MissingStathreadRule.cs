using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Main</c> with <c>Application.Run(…)</c> and without <c>[STAThread]</c>: the clipboard, dialogs and drag and
/// drop then fail.
/// </summary>
[LydiusRule(
    "csharp/missing-stathread",
    FindingKind.Sast,
    "Windows program without [STAThread]",
    Severity.Medium,
    "Main with Application.Run(…) and without [STAThread]: the clipboard, dialogs and drag and drop then fail.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4210",
    Group = "Reliability")]
public sealed class MissingStathreadRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.ValueText == "Main" && node.Has(SyntaxKind.StaticKeyword) && !Facts.HasAttribute(node.AttributeLists, "STAThread", "MTAThread") && node.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => i.Expression.ToString() is "Application.Run") && node.SyntaxTree.GetRoot(ct).DescendantNodes().OfType<UsingDirectiveSyntax>().Any(u => u.Name?.ToString() == "System.Windows.Forms") ? At(node, node.Identifier, "The clipboard and file dialogs fail. Add [STAThread].") : null;
}
