using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Events whose delegate does not take <c>(object sender, … e)</c>, and delegates of that form where
/// <c>EventHandler&lt;T&gt;</c> would do.
/// </summary>
[LydiusRule(
    "csharp/event-handler-signature",
    FindingKind.Sast,
    "Event with an unusual delegate",
    Severity.Info,
    "Events whose delegate does not take (object sender, … e), and delegates of that form where EventHandler<T> would do.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3906",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EventHandlerSignatureRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            DelegateDeclarationSyntax { ParameterList.Parameters: [{ Type: { } sender }, { Type: { } e }], ReturnType: PredefinedTypeSyntax returned } handler when returned.Keyword.IsKind(SyntaxKind.VoidKeyword) && sender.ToString().TrimEnd('?') == "object" && e.ToString().EndsWith("EventArgs", StringComparison.Ordinal) => At(node, handler.Identifier, $"EventHandler<{e}> already is this delegate."),
            EventFieldDeclarationSyntax { Declaration.Type: { } type } @event when model.GetTypeInfo(type, ct).Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } && !(invoke.Parameters is [{ Type.SpecialType: SpecialType.System_Object }, _] && invoke.ReturnsVoid) => At(type, "Readers expect (object? sender, … e). Use EventHandler<T>."),
            _ => null,
        };
}
