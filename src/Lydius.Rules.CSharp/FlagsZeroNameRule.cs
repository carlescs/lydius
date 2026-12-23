using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[Flags]</c> enums whose member with the value 0 is not called <c>None</c>.
/// </summary>
[LydiusRule(
    "csharp/flags-zero-name",
    FindingKind.Sast,
    "Zero value of a flags enum not named None",
    Severity.Info,
    "[Flags] enums whose member with the value 0 is not called None.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2346",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FlagsZeroNameRule : CSharpNodeRule<EnumMemberDeclarationSyntax>
{
    protected override RuleMatch? Check(EnumMemberDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is EnumDeclarationSyntax type && Facts.HasAttribute(type.AttributeLists, "Flags") && node.EqualsValue?.Value is { } value && Expressions.IntegerConstant(value, model, ct) == 0 && node.Identifier.ValueText != "None"
            ? At(node, node.Identifier, "Zero means that no flag is set. Name it None.")
            : null;
}
