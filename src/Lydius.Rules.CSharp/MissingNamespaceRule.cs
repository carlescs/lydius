using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes, records, structs, interfaces, enums and delegates declared outside any namespace (like .NET's CA1050): they
/// land in the global namespace, where they can clash with types of the same name in other assemblies and cannot be
/// told apart by a <c>using</c>. <c>partial class Program</c>, the usual way to open a top-level program to
/// <c>WebApplicationFactory&lt;Program&gt;</c> in tests, is not reported.
/// </summary>
[LydiusRule(
    "csharp/missing-namespace",
    FindingKind.Sast,
    "Type outside a namespace",
    Severity.Low,
    "Classes, records, structs, interfaces, enums and delegates declared in the global namespace.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1050",
    Group = "Maintainability")]
public sealed class MissingNamespaceRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        if (root is not CompilationUnitSyntax unit)
        {
            yield break;
        }

        foreach (var member in unit.Members)
        {
            ct.ThrowIfCancellationRequested();
            var (identifier, kind) = member switch
            {
                BaseTypeDeclarationSyntax type when !IsProgramPartial(type) => (type.Identifier, Kind(type)),
                DelegateDeclarationSyntax @delegate => (@delegate.Identifier, "delegate"),
                _ => (default, null),
            };

            if (kind is not null)
            {
                yield return new RuleMatch(
                    member,
                    $"The {kind} {identifier.ValueText} is declared outside any namespace, so it lands in the global namespace where it can clash with other types of that name. Declare it in a namespace (a file-scoped 'namespace ...;' is enough).",
                    Span: identifier.Span);
            }
        }
    }

    private static string Kind(BaseTypeDeclarationSyntax type) => type switch
    {
        RecordDeclarationSyntax => "record",
        ClassDeclarationSyntax => "class",
        StructDeclarationSyntax => "struct",
        InterfaceDeclarationSyntax => "interface",
        EnumDeclarationSyntax => "enum",
        _ => "type",
    };

    private static bool IsProgramPartial(BaseTypeDeclarationSyntax type) =>
        type is ClassDeclarationSyntax { Identifier.ValueText: "Program" } && type.Modifiers.Any(SyntaxKind.PartialKeyword);
}
