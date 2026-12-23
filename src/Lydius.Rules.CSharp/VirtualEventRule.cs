using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>virtual</c> events without accessors: an override gets its own list of handlers, so subscribers of one never
/// hear the other.
/// </summary>
[LydiusRule(
    "csharp/virtual-event",
    FindingKind.Sast,
    "Virtual field-like event",
    Severity.Medium,
    "virtual events without accessors: an override gets its own list of handlers, so subscribers of one never hear the other.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2290",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class VirtualEventRule : CSharpNodeRule<EventFieldDeclarationSyntax>
{
    protected override RuleMatch? Check(EventFieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.VirtualKeyword) ? At(node, node.Declaration.Variables[0].Identifier, "An override gets its own list of handlers. Make the event non-virtual and raise it from a virtual method.") : null;
}
