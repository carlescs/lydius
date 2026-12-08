using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Core.Tests.Rules;

public sealed class RuleCatalogTests
{
    [Fact]
    public void Advisories_are_turned_off_together()
    {
        Assert.Equal(RuleCatalog.VulnerableDependencyId, RuleCatalog.CatalogIdFor(FindingKind.Sca, "GHSA-aaaa-bbbb-cccc"));
        Assert.Equal("csharp/weak-hash", RuleCatalog.CatalogIdFor(FindingKind.Sast, "csharp/weak-hash"));
    }

    [Fact]
    public void Rules_are_on_unless_turned_off()
    {
        string[] disabled = ["csharp/weak-hash", RuleCatalog.VulnerableDependencyId];

        Assert.False(RuleCatalog.IsEnabled(FindingKind.Sast, "csharp/weak-hash", disabled));
        Assert.False(RuleCatalog.IsEnabled(FindingKind.Sca, "GHSA-aaaa-bbbb-cccc", disabled));
        Assert.True(RuleCatalog.IsEnabled(FindingKind.Sast, "csharp/sql-injection", disabled));
        Assert.True(RuleCatalog.IsEnabled(FindingKind.Secret, "secret/not-in-the-catalog", disabled));
        Assert.True(RuleCatalog.IsEnabled(FindingKind.Sast, "csharp/weak-hash", []));
    }
}
