using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Blazor methods marked <c>[JSInvokable]</c> that are not <c>public</c>: JavaScript cannot find them, and the call
/// fails at run time.
/// </summary>
[LydiusRule(
    "csharp/js-invokable-not-public",
    FindingKind.Sast,
    "[JSInvokable] method that is not public",
    Severity.Medium,
    "Blazor methods marked [JSInvokable] that are not public: JavaScript cannot find them, and the call fails at run time.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6798",
    Group = "Reliability")]
public sealed class JsInvokableNotPublicRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "JSInvokable") && !node.Has(SyntaxKind.PublicKeyword)
            ? At(node, node.Identifier, $"JavaScript can only call public methods, so calls to {node.Identifier.ValueText} fail. Make it public.")
            : null;
}
