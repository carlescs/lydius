using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Core.Tests.Findings;

public sealed class ScaFindingMessageTests
{
    [Fact]
    public void Affected_packages_are_read_back_from_the_message()
    {
        var message = ScaFindingMessage.Format("@acme/widgets", ["2.0.0", "2.1.0"], "GHSA-x (CVE-1): Bad is affected by worse. Fixed in 2.2.0.");

        Assert.Equal("@acme/widgets 2.0.0, 2.1.0 is affected by GHSA-x (CVE-1): Bad is affected by worse. Fixed in 2.2.0.", message);
        Assert.Equal([new PackageRef("@acme/widgets", "2.0.0"), new PackageRef("@acme/widgets", "2.1.0")], ScaFindingMessage.AffectedPackages(message));
    }

    [Theory]
    [InlineData("Hardcoded password in connection string")]
    [InlineData(" is affected by GHSA-x")]
    [InlineData("lodash is affected by GHSA-x")]
    public void Other_messages_name_no_packages(string message) =>
        Assert.Empty(ScaFindingMessage.AffectedPackages(message));
}
