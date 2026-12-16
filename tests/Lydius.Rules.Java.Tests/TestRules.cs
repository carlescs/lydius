using Lydius.Analyzers.Java.Rules;
using Lydius.Plugins;
using Lydius.Rules.Java;

namespace Lydius.Rules.Java.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<IJavaRule> All { get; } = RuleFactory.Create<IJavaRule>(typeof(SqlInjectionRule).Assembly);
}
