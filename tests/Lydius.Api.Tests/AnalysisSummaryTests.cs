using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Lydius.Api.Tests;

public sealed class AnalysisSummaryTests
{
    [Theory]
    [InlineData("ping @octocat", "ping @​octocat")]
    [InlineData("<img src=x onerror=alert(1)>", "&lt;img src=x onerror=alert(1)&gt;")]
    [InlineData("see [here](https://evil.example)", "see \\[here\\](https://evil.example)")]
    [InlineData("a | b\nc", "a \\| b c")]
    [InlineData("**bold** `code` _it_", "\\*\\*bold\\*\\* \\`code\\` \\_it\\_")]
    public void Finding_text_cannot_format_link_mention_or_break_the_table(string text, string expected) =>
        Assert.Equal(expected, AnalysisSummary.Escape(text));

    [Fact]
    public void Paths_stay_in_one_code_span() =>
        Assert.Equal("`a'b\\|c d`", AnalysisSummary.Code("a`b|c\nd"));

    [Fact]
    public void Long_lists_are_cut_and_counted()
    {
        var issues = Enumerable.Range(0, 40).Select(i => new SummaryIssue(Severity.High, "r", $"f{i}.cs", i, "m")).ToList();

        var summary = AnalysisSummary.Build(new SummaryInput(
            GateStatus.Failed, "40 new critical or high issue(s).", "main", "0123456789", 40, 0, 0, issues, [], AnalysisUrl: null));

        Assert.Equal(AnalysisSummary.MaxRows, summary.Split('\n').Count(l => l.StartsWith("| 🟠", StringComparison.Ordinal)));
        Assert.Contains("_…and 15 more._", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Fixed issues", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Open the analysis", summary, StringComparison.Ordinal);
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
