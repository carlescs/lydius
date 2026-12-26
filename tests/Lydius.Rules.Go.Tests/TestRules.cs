using Lydius.Analyzers.Go.Rules;
using Lydius.Plugins;
using Lydius.Rules.Go;

namespace Lydius.Rules.Go.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<IGoRule> All { get; } = RuleFactory.Create<IGoRule>(typeof(SqlInjectionRule).Assembly);
}
