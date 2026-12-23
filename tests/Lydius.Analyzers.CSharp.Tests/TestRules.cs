using Lydius.Analyzers.CSharp.Rules;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>
/// The first-party plugin's rules, created as a host would: those that run by default, and the architecture rules, as
/// projects get them. The rules that are off by default have their tests in <c>Lydius.Rules.CSharp.Tests</c>.
/// </summary>
internal static class TestRules
{
    public static IReadOnlyList<ICSharpRule> All { get; } = RuleFactory.Create<ICSharpRule>(
        typeof(WeakHashRule).Assembly, include: r => r.EnabledByDefault || r.Id is "csharp/high-coupling" or "csharp/low-cohesion");
}
