using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A name for later: giving it a meaning then breaks who used it.
/// </summary>
[LydiusRule(
    "csharp/reserved-enum-member",
    FindingKind.Sast,
    "Enum member named Reserved",
    Severity.Info,
    "A name for later: giving it a meaning then breaks who used it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4016",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class ReservedEnumMemberRule : CSharpNodeRule<EnumMemberDeclarationSyntax>
{
    protected override RuleMatch? Check(EnumMemberDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.ValueText.Equals("Reserved", StringComparison.OrdinalIgnoreCase) ? At(node, node.Identifier, "Adding a member later breaks nobody; renaming this one does. Remove it.") : null;
}
