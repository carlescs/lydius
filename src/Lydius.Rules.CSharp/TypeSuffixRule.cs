using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes deriving from <c>Exception</c>, <c>EventArgs</c> or <c>Attribute</c> whose name does not end so, and enums
/// whose name ends in <c>Enum</c> or <c>Flags</c>.
/// </summary>
[LydiusRule(
    "csharp/type-suffix",
    FindingKind.Sast,
    "Type name without its usual suffix",
    Severity.Low,
    "Classes deriving from Exception, EventArgs or Attribute whose name does not end so, and enums whose name ends in Enum or Flags.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3376",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeSuffixRule : CSharpNodeRule<BaseTypeDeclarationSyntax>
{
    protected override RuleMatch? Check(BaseTypeDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var name = node.Identifier.ValueText;
        if (node is EnumDeclarationSyntax)
        {
            return name.Length > 5 && (name.EndsWith("Enum", StringComparison.Ordinal) || name.EndsWith("Flags", StringComparison.Ordinal))
                ? At(node, node.Identifier, $"The suffix of {name} only repeats that it is an enum. Leave it out.")
                : null;
        }

        var suffix = node is ClassDeclarationSyntax && model.GetDeclaredSymbol(node, ct) is INamedTypeSymbol { BaseType: { } parent }
            ? Suffixes.FirstOrDefault(s => Facts.IsOrDerives(parent, "System." + s))
            : null;
        return suffix is not null && !name.EndsWith(suffix, StringComparison.Ordinal) ? At(node, node.Identifier, $"{name} is an {suffix}; end its name in {suffix} so readers know.") : null;
    }

    private static readonly string[] Suffixes = ["Exception", "EventArgs", "Attribute"];
}
