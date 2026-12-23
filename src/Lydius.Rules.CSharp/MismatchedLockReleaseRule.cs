using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ReaderWriterLockSlim</c> (and <c>ReaderWriterLock</c>) entered in one mode and released only in another in the
/// same method: the release throws and the lock stays held.
/// </summary>
[LydiusRule(
    "csharp/mismatched-lock-release",
    FindingKind.Sast,
    "Lock released in another mode",
    Severity.High,
    "ReaderWriterLockSlim (and ReaderWriterLock) entered in one mode and released only in another in the same method: the release throws and the lock stays held.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-7131",
    Group = "Reliability")]
public sealed class MismatchedLockReleaseRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var calls = node.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(i => Facts.Receiver(i) is not null)
            .Select(i => (Call: i, Lock: Facts.Receiver(i)!.ToString(), Name: Facts.CalledName(i) ?? string.Empty)).ToList();
        foreach (var (call, target, name) in calls)
        {
            if (Pairs.FirstOrDefault(p => p.Release == name) is not { Release: not null } released)
            {
                continue;
            }

            var entered = calls.Where(c => c.Lock == target).Select(c => Pairs.FirstOrDefault(p => p.Enter == c.Name || "Try" + p.Enter == c.Name)).Where(p => p.Enter is not null && p.Family == released.Family).ToList();
            if (entered.Count > 0 && !entered.Contains(released) && Facts.TypeOf(Facts.Receiver(call)!, model, ct) is { Name: "ReaderWriterLockSlim" or "ReaderWriterLock" })
            {
                return At(call, $"{target} was entered with {entered[0].Enter}, so {name} throws and the lock stays held. Call {entered[0].Release}.");
            }
        }

        return null;
    }

    private static readonly (string Family, string Enter, string Release)[] Pairs =
    [
        ("slim", "EnterReadLock", "ExitReadLock"), ("slim", "EnterWriteLock", "ExitWriteLock"), ("slim", "EnterUpgradeableReadLock", "ExitUpgradeableReadLock"),
        ("old", "AcquireReaderLock", "ReleaseReaderLock"), ("old", "AcquireWriterLock", "ReleaseWriterLock"),
    ];
}
