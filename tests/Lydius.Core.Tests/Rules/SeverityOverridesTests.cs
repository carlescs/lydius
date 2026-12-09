using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Core.Tests.Rules;

public sealed class SeverityOverridesTests
{
    [Fact]
    public void Project_overrides_win_over_server_wide_ones()
    {
        var merged = SeverityOverrides.Merge(
            new SeverityOverrides { ["csharp/weak-hash"] = Severity.High, ["secret/jwt"] = Severity.Low },
            new SeverityOverrides { ["csharp/weak-hash"] = Severity.Info });

        Assert.Equal(Severity.Info, merged["csharp/weak-hash"]);
        Assert.Equal(Severity.Low, merged["secret/jwt"]);
        Assert.Empty(SeverityOverrides.Merge(null, null));
    }

    [Fact]
    public void Applies_to_rules_but_not_to_dependency_advisories()
    {
        var overrides = new SeverityOverrides { ["csharp/weak-hash"] = Severity.Critical };

        Assert.Equal(Severity.Critical, overrides.Apply(FindingKind.Sast, "csharp/weak-hash", Severity.Medium));
        Assert.Equal(Severity.Medium, overrides.Apply(FindingKind.Sast, "csharp/sql-injection", Severity.Medium));
        Assert.Equal(Severity.Low, overrides.Apply(FindingKind.Sca, "csharp/weak-hash", Severity.Low));
        Assert.False(SeverityOverrides.CanOverride(RuleCatalog.VulnerableDependencyId));
    }
}
