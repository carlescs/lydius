using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Locks taken by hand and not released in a <c>finally</c> of the same method (CWE-667, CWE-833):
/// <c>Monitor.Enter</c>/<c>TryEnter</c>, <c>ReaderWriterLockSlim.EnterReadLock</c>/<c>EnterWriteLock</c>/
/// <c>EnterUpgradeableReadLock</c>/<c>TryEnter…</c>, <c>ReaderWriterLock.AcquireReaderLock</c>/<c>AcquireWriterLock</c>,
/// <c>SpinLock.Enter</c>/<c>TryEnter</c> and <c>Mutex.WaitOne</c>. An exception between taking and releasing such a
/// lock leaves it held, and every later caller waits forever; releasing it in another method makes that hard to see.
/// Use <c>lock</c>, <c>using</c>, or <c>try</c>/<c>finally</c> with the release in the <c>finally</c>.
/// </summary>
[LydiusRule(
    "csharp/unreleased-lock",
    FindingKind.Sast,
    "Lock not released in finally",
    Severity.Medium,
    "Monitor, ReaderWriterLockSlim, SpinLock and Mutex locks taken without a release in a finally of the same method.",
    HelpUri = "https://cwe.mitre.org/data/definitions/667.html",
    Group = "Reliability")]
public sealed class UnreleasedLockRule : ICSharpRule
{
    private static readonly Dictionary<string, (string Type, string[] Releases)> Acquires = new(StringComparer.Ordinal)
    {
        ["Enter"] = ("", ["Exit"]),
        ["TryEnter"] = ("", ["Exit"]),
        ["EnterReadLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitReadLock"]),
        ["TryEnterReadLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitReadLock"]),
        ["EnterWriteLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitWriteLock"]),
        ["TryEnterWriteLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitWriteLock"]),
        ["EnterUpgradeableReadLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitUpgradeableReadLock"]),
        ["TryEnterUpgradeableReadLock"] = ("System.Threading.ReaderWriterLockSlim", ["ExitUpgradeableReadLock"]),
        ["AcquireReaderLock"] = ("System.Threading.ReaderWriterLock", ["ReleaseReaderLock", "ReleaseLock"]),
        ["AcquireWriterLock"] = ("System.Threading.ReaderWriterLock", ["ReleaseWriterLock", "ReleaseLock"]),
        ["WaitOne"] = ("System.Threading.Mutex", ["ReleaseMutex"]),
    };

    private static readonly string[] EnterTypes = ["System.Threading.Monitor", "System.Threading.SpinLock"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (invocation.Expression is not MemberAccessExpressionSyntax access
                || !Acquires.TryGetValue(access.Name.Identifier.ValueText, out var acquire)
                || CallTarget.Of(invocation, model, ct) is not { ContainingType: { IsResolved: true } type }
                || !Takes(acquire.Type, type, access.Expression, model, ct)
                || Function(invocation) is not { } function
                || ReleasedInFinally(function, access, acquire.Releases))
            {
                continue;
            }

            yield return new RuleMatch(
                invocation,
                $"The lock taken by '{access.Name.Identifier.ValueText}' is not released in a finally block of this method, so an exception (or a path that forgets the release) leaves it held and later callers wait forever (CWE-667). Release it with '{acquire.Releases[0]}' in a finally, or use lock/using.");
        }
    }

    /// <summary>Whether the call is the lock method of <paramref name="lockType"/> (Monitor or SpinLock for <c>Enter</c>).</summary>
    private static bool Takes(string lockType, TypeRef declaringType, ExpressionSyntax receiver, SemanticModel model, CancellationToken ct) => lockType switch
    {
        "" => declaringType.IsAny(EnterTypes),
        // WaitOne is declared on WaitHandle: only a Mutex receiver is a lock.
        "System.Threading.Mutex" => TypeRef.From(model.GetTypeInfo(receiver, ct).Type)?.Is(lockType) == true,
        _ => declaringType.Is(lockType),
    };

    private static SyntaxNode? Function(SyntaxNode node) =>
        node.Ancestors().FirstOrDefault(n => n is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax
            or AnonymousFunctionExpressionSyntax or ArrowExpressionClauseSyntax { Parent: PropertyDeclarationSyntax });

    /// <summary>A release on the same receiver (or, for static Monitor calls, with the same first argument) in a finally block.</summary>
    private static bool ReleasedInFinally(SyntaxNode function, MemberAccessExpressionSyntax acquire, string[] releases)
    {
        var acquireCall = (InvocationExpressionSyntax)acquire.Parent!;
        var isStatic = Expressions.NameOf(acquire.Expression) == "Monitor";
        foreach (var block in function.DescendantNodes().OfType<FinallyClauseSyntax>())
        {
            foreach (var release in block.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (release.Expression is not MemberAccessExpressionSyntax releaseAccess || !releases.Contains(releaseAccess.Name.Identifier.ValueText))
                {
                    continue;
                }

                if (!isStatic && Expressions.AreSame(releaseAccess.Expression, acquire.Expression))
                {
                    return true;
                }

                if (isStatic && release.ArgumentList.Arguments.FirstOrDefault() is { } released
                    && acquireCall.ArgumentList.Arguments.FirstOrDefault() is { } acquired
                    && Expressions.AreSame(released.Expression, acquired.Expression))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
