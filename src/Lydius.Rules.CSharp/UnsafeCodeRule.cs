using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>unsafe</c> blocks and members (CWE-119): pointer code is not bounds-checked, so a wrong length or offset reads
/// or writes outside the buffer, the memory corruption that safe C# rules out. Prefer <c>Span&lt;T&gt;</c>,
/// <c>MemoryMarshal</c> and <c>stackalloc</c> into a span; keep the unsafe parts small and reviewed. Off by default:
/// turn it on for code that should have none.
/// </summary>
[LydiusRule(
    "csharp/unsafe-code",
    FindingKind.Sast,
    "Unsafe code",
    Severity.Low,
    "unsafe blocks and members, where pointer code is not bounds-checked.",
    HelpUri = "https://cwe.mitre.org/data/definitions/119.html",
    Group = "Security",
    EnabledByDefault = false,
    IsSecurityHotspot = true)]
public sealed class UnsafeCodeRule : ICSharpRule
{
    private const string Message =
        "Code in an unsafe context is not bounds-checked, so a wrong length or offset corrupts memory (CWE-119). Prefer Span<T> and MemoryMarshal, or keep this block small and reviewed.";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case UnsafeStatementSyntax statement when !InUnsafeContext(statement):
                    yield return new RuleMatch(statement, Message, Span: statement.UnsafeKeyword.Span);
                    break;
                case MemberDeclarationSyntax member when member.Modifiers.FirstOrDefault(m => m.IsKind(SyntaxKind.UnsafeKeyword)) is { RawKind: not 0 } keyword && !InUnsafeContext(member):
                    yield return new RuleMatch(member, Message, Span: keyword.Span);
                    break;
                case LocalFunctionStatementSyntax function when function.Modifiers.FirstOrDefault(m => m.IsKind(SyntaxKind.UnsafeKeyword)) is { RawKind: not 0 } keyword && !InUnsafeContext(function):
                    yield return new RuleMatch(function, Message, Span: keyword.Span);
                    break;
            }
        }
    }

    /// <summary>Inside an unsafe type, member or block already reported.</summary>
    private static bool InUnsafeContext(SyntaxNode node) =>
        node.Ancestors().Any(a => a is UnsafeStatementSyntax
            || a is MemberDeclarationSyntax m && m.Modifiers.Any(SyntaxKind.UnsafeKeyword)
            || a is LocalFunctionStatementSyntax f && f.Modifiers.Any(SyntaxKind.UnsafeKeyword));
}
