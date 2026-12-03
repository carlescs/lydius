using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Analyzers.Secrets.Tests;

/// <summary>The server lists rules from <see cref="RuleCatalog"/> without loading the analyzers, so it must match them.</summary>
public sealed class RuleCatalogTests
{
    [Fact]
    public void Every_rule_is_in_the_catalog_with_the_same_severity()
    {
        var catalog = RuleCatalog.All.Where(r => r.Kind == FindingKind.Secret).ToList();

        Assert.Equal(
            SecretRules.All.Select(r => (r.Id, (Severity?)r.Severity)).Order(),
            catalog.Select(r => (r.Id, r.Severity)).Order());
    }
}
