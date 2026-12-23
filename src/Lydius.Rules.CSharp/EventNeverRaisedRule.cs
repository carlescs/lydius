using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Events their class only declares: subscribers wait for something that never comes (interface members, abstract
/// events and overrides are left out).
/// </summary>
[LydiusRule(
    "csharp/event-never-raised",
    FindingKind.Sast,
    "Event that is never raised",
    Severity.Low,
    "Events their class only declares: subscribers wait for something that never comes (interface members, abstract events and overrides are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3264",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class EventNeverRaisedRule : CSharpNodeRule<EventFieldDeclarationSyntax>
{
    protected override RuleMatch? Check(EventFieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ClassDeclarationSyntax type && !Facts.IsPartial(type) && !node.Modifiers.Any(m => m.Kind() is SyntaxKind.AbstractKeyword or SyntaxKind.OverrideKeyword or SyntaxKind.VirtualKeyword or SyntaxKind.ExternKeyword) && node.AttributeLists.Count == 0
            && node.Declaration.Variables[0].Identifier is var name && Facts.TimesNamed(type, name.ValueText) == 1
            && model.GetDeclaredSymbol(node.Declaration.Variables[0], ct) is IEventSymbol symbol && !symbol.ContainingType.AllInterfaces.Any(i => i.GetMembers(symbol.Name).Length > 0 || i.TypeKind == TypeKind.Error)
            ? At(node, name, $"Nothing raises {name.ValueText}. Raise it, or remove it.")
            : null;
}
