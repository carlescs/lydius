using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Plugins;
using Lydius.Rules.TypeScript;

namespace Lydius.Rules.TypeScript.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ITypeScriptRule> All { get; } = RuleFactory.Create<ITypeScriptRule>(typeof(XssRule).Assembly);
}
