using Lydius.Analyzers.Secrets;
using Lydius.Plugins;
using Lydius.Rules.Secrets;

namespace Lydius.Analyzers.Secrets.Tests;

/// <summary>The first-party plugin's secret rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ISecretRule> All { get; } = RuleFactory.Create<ISecretRule>(typeof(GitHubTokenRule).Assembly);
}
