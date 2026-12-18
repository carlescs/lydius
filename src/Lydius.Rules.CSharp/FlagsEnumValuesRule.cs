using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Members of a <c>[Flags]</c> enum left to their implicit value when that value is not zero or a power of two
/// (<c>[Flags] enum E { A = 1, B = 2, C }</c> makes <c>C == 3 == A | B</c>), so combining and testing flags mixes
/// them up (CWE-1076). Members with an explicit value, combinations included, are left alone.
/// </summary>
[LydiusRule(
    "csharp/flags-enum-values",
    FindingKind.Sast,
    "Flags enum member without a flag value",
    Severity.Low,
    "[Flags] enum members whose implicit value is not zero or a single bit.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1076.html",
    Group = "Reliability")]
public sealed class FlagsEnumValuesRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var declaration in root.DescendantNodes().OfType<EnumDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!declaration.AttributeLists.SelectMany(l => l.Attributes).Any(a => Expressions.NameOf(a.Name) is "Flags" or "FlagsAttribute"))
            {
                continue;
            }

            foreach (var member in declaration.Members.Where(m => m.EqualsValue is null))
            {
                if (model.GetDeclaredSymbol(member, ct) is IFieldSymbol { HasConstantValue: true, ConstantValue: var raw }
                    && ToUInt64(raw) is { } value && value != 0 && (value & (value - 1)) != 0)
                {
                    yield return new RuleMatch(
                        member,
                        $"'{member.Identifier.ValueText}' gets the implicit value {value}, which is not a single bit, so it overlaps other flags of '{declaration.Identifier.ValueText}' (CWE-1076). Give it an explicit power-of-two value, or a combination written out ('A | B').");
                }
            }
        }
    }

    private static ulong? ToUInt64(object? value) => value switch
    {
        int i => unchecked((ulong)i),
        uint u => u,
        long l => unchecked((ulong)l),
        ulong ul => ul,
        short s => unchecked((ulong)s),
        ushort us => us,
        byte b => b,
        sbyte sb => unchecked((ulong)sb),
        _ => null,
    };
}
