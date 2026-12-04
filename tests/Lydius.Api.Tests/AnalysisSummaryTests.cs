using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Lydius.Api.Tests;

public sealed class AnalysisSummaryTests
{
    [Fact]
    public void Long_lists_are_cut_and_counted()
    {
        var issues = Enumerable.Range(0, 40).Select(i => new SummaryIssue(Severity.High, "r", $"f{i}.cs", i, "m")).ToList();

        var summary = AnalysisSummary.Build(new SummaryInput(
            GateStatus.Failed, "40 new critical or high issue(s).", "main", "0123456789", 40, 0, 0, 0, issues, [], AnalysisUrl: null));

        Assert.Equal(AnalysisSummary.MaxRows, summary.Split('\n').Count(l => l.StartsWith("| 🟠", StringComparison.Ordinal)));
        Assert.Contains("_…and 15 more._", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Fixed issues", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Open the analysis", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("dismissed", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Dismissed_issues_are_mentioned_but_not_counted()
    {
        var summary = AnalysisSummary.Build(new SummaryInput(
            GateStatus.Passed, "No new critical or high issues.", "main", "0123456789", 0, 2, 0, 3, [], [], AnalysisUrl: null));

        Assert.Contains("**0 new**, 2 existing, 0 fixed (3 dismissed, not counted).", summary, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "/lydius", "https://ci-host/lydius/")]
    [InlineData("https://lydius.example.com", "", "https://lydius.example.com/")]
    [InlineData("https://example.com/tools/lydius/", "", "https://example.com/tools/lydius/")]
    public void Dashboard_url_comes_from_configuration_or_the_request(string? configured, string pathBase, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("ci-host");
        context.Request.PathBase = pathBase;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Lydius:PublicUrl"] = configured })
            .Build();

        Assert.Equal(new Uri(expected), Endpoints.AnalysisEndpoints.DashboardUrl(context.Request, configuration));
    }
}
