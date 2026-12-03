using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Analyzers.CSharp.Tests;

/// <summary>The server lists rules from <see cref="RuleCatalog"/> without loading the analyzers, so it must match them.</summary>
public sealed class RuleCatalogTests
{
    [Fact]
    public void Every_rule_is_in_the_catalog_with_the_same_severity_and_help()
    {
        var catalog = RuleCatalog.All.Where(r => r.Kind == FindingKind.Sast).ToList();

        Assert.Equal(
            CSharpAnalyzer.DefaultRules.Select(r => (r.Id, (Severity?)r.Severity, (Uri?)r.HelpUri)).OrderBy(r => r.Id, StringComparer.Ordinal),
            catalog.Select(r => (r.Id, r.Severity, r.HelpUri)).OrderBy(r => r.Id, StringComparer.Ordinal));
    }
}
