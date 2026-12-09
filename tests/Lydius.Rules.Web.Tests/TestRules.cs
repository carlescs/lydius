using Lydius.Analyzers.Web.Rules;
using Lydius.Plugins;
using Lydius.Rules.Web;

namespace Lydius.Rules.Web.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<IHtmlRule> Html { get; } = RuleFactory.Create<IHtmlRule>(typeof(MissingAltRule).Assembly);

    public static IReadOnlyList<ICssRule> Css { get; } = RuleFactory.Create<ICssRule>(typeof(MissingAltRule).Assembly);

    public static IEnumerable<object> All => [.. Html, .. Css];
}
