using Lydius.Analyzers.CSharp.Rules;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>The first-party plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ICSharpRule> All { get; } = RuleFactory.Create<ICSharpRule>(typeof(WeakHashRule).Assembly);
}
