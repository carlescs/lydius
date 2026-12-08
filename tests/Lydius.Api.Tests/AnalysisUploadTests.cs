using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

public sealed class AnalysisUploadTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static readonly UploadedFinding CriticalA = Finding("A", Severity.Critical);
    private static readonly UploadedFinding HighB = Finding("B", Severity.High);
    private static readonly UploadedFinding MediumC = Finding("C", Severity.Medium);
    private static readonly UploadedFinding HighD = Finding("D", Severity.High);

    [Fact]
    public async Task Requires_a_project_token()
    {
        using var client = server.CreateClient(bearerToken: null);

        var response = await client.PostAsJsonAsync("/api/analyses", Upload("main", "aaaaaaa"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task First_analysis_establishes_the_baseline_and_passes()
    {
        var (projectId, token) = await server.CreateProjectAsync();

        var result = await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA, HighB, MediumC));

        Assert.Equal(GateStatus.Passed, result.Gate);
        Assert.Null(result.BaselineAnalysisId);
        Assert.Equal((0, 3, 0), (result.NewIssues, result.ExistingIssues, result.FixedIssues));
        await using var db = server.Database.CreateDbContext();
        var issues = await db.Issues.Where(i => i.ProjectId == projectId).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(3, issues.Count);
        Assert.All(issues, i => Assert.Equal(IssueStatus.Open, i.Status));
    }

    [Fact]
    public async Task New_high_issues_fail_the_gate_and_vanished_ones_are_fixed()
    {
        var (_, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA, HighB, MediumC));

        var second = await UploadAsync(token, Upload("main", "b2b2b2b", CriticalA, MediumC, HighD));

        Assert.Equal(GateStatus.Failed, second.Gate);
        Assert.Equal("1 new critical or high issue(s).", second.GateReason);
        Assert.Equal(first.AnalysisId, second.BaselineAnalysisId);
        Assert.Equal(("main", "a1a1a1a"), (second.BaselineBranch, second.BaselineCommitSha));
        Assert.Equal((1, 2, 1), (second.NewIssues, second.ExistingIssues, second.FixedIssues));
        Assert.Equal([HighD.Fingerprint], second.NewFingerprints);

        await using var db = server.Database.CreateDbContext();
        var issueB = await db.Issues.SingleAsync(i => i.Fingerprint == HighB.Fingerprint && i.LastSeenAnalysisId == first.AnalysisId, TestContext.Current.CancellationToken);
        Assert.Equal((IssueStatus.Fixed, second.AnalysisId), (issueB.Status, issueB.FixedInAnalysisId));
        var stored = await db.Findings.Where(f => f.AnalysisId == second.AnalysisId).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal([HighD.Fingerprint], stored.Where(f => f.IsNew).Select(f => f.Fingerprint));
    }

    [Fact]
    public async Task New_medium_issues_do_not_fail_the_gate()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA));

        var result = await UploadAsync(token, Upload("main", "b2b2b2b", CriticalA, MediumC));

        Assert.Equal(GateStatus.Passed, result.Gate);
        Assert.Equal(1, result.NewIssues);
    }

    [Fact]
    public async Task A_fixed_issue_that_comes_back_is_reopened_and_new_again()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a", HighB));
        await UploadAsync(token, Upload("main", "b2b2b2b"));

        var result = await UploadAsync(token, Upload("main", "c3c3c3c", HighB));

        Assert.Equal(GateStatus.Failed, result.Gate);
        await using var db = server.Database.CreateDbContext();
        var issue = await db.Issues.SingleAsync(i => i.LastSeenAnalysisId == result.AnalysisId, TestContext.Current.CancellationToken);
        Assert.Equal(IssueStatus.Open, issue.Status);
        Assert.Null(issue.FixedInAnalysisId);
    }

    [Fact]
    public async Task A_new_branch_is_compared_with_main_then_with_itself()
    {
        var (_, token) = await server.CreateProjectAsync();
        var main = await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA, MediumC));

        var prFirst = await UploadAsync(token, Upload("feature/x", "f1f1f1f", CriticalA, MediumC, HighD));
        var prSecond = await UploadAsync(token, Upload("feature/x", "f2f2f2f", CriticalA, MediumC, HighD));

        Assert.Equal((main.AnalysisId, "main"), (prFirst.BaselineAnalysisId, prFirst.BaselineBranch));
        Assert.Equal(GateStatus.Failed, prFirst.Gate);
        Assert.Equal([HighD.Fingerprint], prFirst.NewFingerprints);

        Assert.Equal((prFirst.AnalysisId, "feature/x"), (prSecond.BaselineAnalysisId, prSecond.BaselineBranch));
        Assert.Equal(GateStatus.Passed, prSecond.Gate);
        Assert.Equal(0, prSecond.NewIssues);
    }

    [Fact]
    public async Task A_merge_request_is_always_compared_with_its_target_branch()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA, MediumC));
        var develop = await UploadAsync(token, Upload("develop", "d1d1d1d", CriticalA, MediumC, HighB));

        var first = await UploadAsync(token, Upload("feature/x", "f1f1f1f", CriticalA, HighB, HighD) with { MergeRequest = new("12", "develop") });
        var second = await UploadAsync(token, Upload("feature/x", "f2f2f2f", CriticalA, HighB, HighD) with { MergeRequest = new("12", "develop") });

        // The request's own earlier scan does not hide what it introduces: the gate fails until HighD is gone.
        foreach (var result in new[] { first, second })
        {
            Assert.Equal((develop.AnalysisId, "develop", "d1d1d1d"), (result.BaselineAnalysisId, result.BaselineBranch, result.BaselineCommitSha));
            Assert.Equal(GateStatus.Failed, result.Gate);
            Assert.Equal([HighD.Fingerprint], result.NewFingerprints);
            Assert.Equal((1, 2, 1), (result.NewIssues, result.ExistingIssues, result.FixedIssues)); // MediumC fixed by the request
        }

        await using var db = server.Database.CreateDbContext();
        var stored = await db.Analyses.SingleAsync(a => a.Id == second.AnalysisId, TestContext.Current.CancellationToken);
        Assert.Equal(("12", "develop"), (stored.MergeRequestId, stored.TargetBranch));
        Assert.Contains("Compared with `develop` @ `d1d1d1d`", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stores_merge_request_title_and_url()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a"));

        var result = await UploadAsync(
            token,
            Upload("feature/x", "f1f1f1f") with
            {
                MergeRequest = new("18", "main", "  Add PR metadata  ", "https://github.com/acme/app/pull/18"),
            });

        await using var db = server.Database.CreateDbContext();
        var stored = await db.Analyses.SingleAsync(a => a.Id == result.AnalysisId, TestContext.Current.CancellationToken);
        Assert.Equal(("Add PR metadata", "https://github.com/acme/app/pull/18"), (stored.MergeRequestTitle, stored.MergeRequestUrl));
    }

    [Fact]
    public async Task A_merge_request_into_a_branch_without_analyses_falls_back_to_the_usual_baseline()
    {
        var (_, token) = await server.CreateProjectAsync();
        var main = await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA));

        var result = await UploadAsync(token, Upload("feature/x", "f1f1f1f", CriticalA, HighD) with { MergeRequest = new("3", "release/1.0") });

        Assert.Equal((main.AnalysisId, "main"), (result.BaselineAnalysisId, result.BaselineBranch));
        Assert.Equal(GateStatus.Failed, result.Gate);
    }

    [Theory]
    [InlineData("", "main", null, null, "mergeRequest.id")]
    [InlineData("7", "", null, null, "mergeRequest.targetBranch")]
    [InlineData("7", "feature/x", null, null, "mergeRequest.targetBranch")]
    [InlineData("7", "main", null, "not-a-url", "mergeRequest.url")]
    [InlineData("7", "main", null, "ftp://example.com/pr/7", "mergeRequest.url")]
    public async Task Invalid_merge_requests_are_rejected(string id, string target, string? title, string? url, string field)
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync(
            "/api/analyses", Upload("feature/x", "a1a1a1a") with { MergeRequest = new(id, target, title, url) }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Oversized_merge_request_title_is_rejected()
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);
        var tooLong = new string('t', MergeRequestRef.MaxTitleLength + 1);

        var response = await client.PostAsJsonAsync(
            "/api/analyses", Upload("feature/x", "a1a1a1a") with { MergeRequest = new("7", "main", tooLong, null) }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("mergeRequest.title", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_branch_scanned_before_main_has_no_baseline()
    {
        var (_, token) = await server.CreateProjectAsync(mainBranch: "trunk");

        var result = await UploadAsync(token, Upload("feature/y", "f1f1f1f", CriticalA));

        Assert.Null(result.BaselineAnalysisId);
        Assert.Equal(GateStatus.Passed, result.Gate);
    }

    [Fact]
    public async Task Issues_triaged_as_wont_fix_do_not_fail_the_gate()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a", HighB));
        await UploadAsync(token, Upload("main", "b2b2b2b"));
        await using (var db = server.Database.CreateDbContext())
        {
            var issue = await db.Issues.SingleAsync(
                i => i.ProjectId == projectId && i.Fingerprint == HighB.Fingerprint && i.Status == IssueStatus.Fixed,
                TestContext.Current.CancellationToken);
            issue.Status = IssueStatus.WontFix;
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var result = await UploadAsync(token, Upload("main", "c3c3c3c", HighB));

        Assert.Equal(GateStatus.Passed, result.Gate);
        Assert.Equal((0, 0, 1), (result.NewIssues, result.ExistingIssues, result.DismissedIssues));
        Assert.Empty(result.NewFingerprints); // no annotations or line comments for dismissed issues
    }

    [Fact]
    public async Task Stores_findings_and_dependencies_per_analysis()
    {
        var (_, token) = await server.CreateProjectAsync();
        var upload = Upload("main", "ABCDEF1234", CriticalA) with
        {
            Dependencies =
            [
                new UploadedDependency(Ecosystem.Npm, "@acme/widgets", "2.1.0", true, "package-lock.json", [new("lodash", "4.17.20"), new("lodash", "4.17.20")]),
                new UploadedDependency(Ecosystem.Npm, "lodash", "4.17.20", true, "package-lock.json"),
            ],
        };

        var result = await UploadAsync(token, upload);

        await using var db = server.Database.CreateDbContext();
        var analysis = await db.Analyses.Include(a => a.Findings).Include(a => a.DependencySnapshot)
            .SingleAsync(a => a.Id == result.AnalysisId, TestContext.Current.CancellationToken);
        Assert.Equal("abcdef1234", analysis.CommitSha);
        Assert.Equal("A", Assert.Single(analysis.Findings).RuleId);
        Assert.NotNull(analysis.DependencySnapshot);
        var dependencies = DependencySnapshotJson.Deserialize(analysis.DependencySnapshot.DependenciesJson);
        Assert.Equal(["@acme/widgets", "lodash"], dependencies.Select(d => d.Name).Order(StringComparer.Ordinal));
        Assert.Equal(["lodash@4.17.20"], dependencies.Single(d => d.Name == "@acme/widgets").DependsOn);
        Assert.Null(dependencies.Single(d => d.Name == "lodash").DependsOn);
    }

    [Fact]
    public async Task Deduplicates_identical_snapshots_content_blobs_and_default_help_uris()
    {
        var (_, token) = await server.CreateProjectAsync();
        var snippet = new CodeSnippet(10, "var cmd = new SqlCommand(\"SELECT \" + userId);");
        var paths = new List<IReadOnlyList<PackageRef>> { new[] { new PackageRef("express", "4.0.0"), new PackageRef("qs", "1.0.0") } };
        var complexity = new ComplexityBreakdown(4, 2, [new("if", 11, 3)]);
        var sast = new UploadedFinding(
            "csharp/sql-injection", FindingKind.Sast, Severity.High, "SQL injection", "src/Repo.cs", 12,
            Fingerprint.Compute("csharp/sql-injection", "src/Repo.cs", "M", null).Value,
            new Uri("https://cwe.mitre.org/data/definitions/89.html"),
            Snippet: snippet, Complexity: complexity);
        var sca = new UploadedFinding(
            "GHSA-1234-5678", FindingKind.Sca, Severity.High, "Vulnerable qs", "package-lock.json", null,
            Fingerprint.Compute("GHSA-1234-5678", "package-lock.json", "npm:qs@1.0.0", null).Value,
            new Uri("https://osv.dev/vulnerability/GHSA-1234-5678"),
            DependencyPaths: paths);
        var deps = new UploadedDependency[]
        {
            new(Ecosystem.Npm, "express", "4.0.0", true, "package-lock.json", [new("qs", "1.0.0")]),
            new(Ecosystem.Npm, "qs", "1.0.0", false, "package-lock.json"),
        };

        var first = await UploadAsync(token, new AnalysisUploadRequest("main", "1111111", [sast, sca], deps));
        var second = await UploadAsync(token, new AnalysisUploadRequest("main", "2222222", [sast, sca], deps));

        await using var db = server.Database.CreateDbContext();
        var analyses = await db.Analyses.Where(a => a.Id == first.AnalysisId || a.Id == second.AnalysisId).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, analyses.Count);
        Assert.NotNull(analyses[0].DependencySnapshotId);
        Assert.Equal(analyses[0].DependencySnapshotId, analyses[1].DependencySnapshotId);

        var storedFindings = await db.Findings.Where(f => f.AnalysisId == first.AnalysisId || f.AnalysisId == second.AnalysisId).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(4, storedFindings.Count);
        Assert.All(storedFindings, f => Assert.Null(f.HelpUri));

        var firstSast = storedFindings.Single(f => f.AnalysisId == first.AnalysisId && f.Kind == FindingKind.Sast);
        var secondSast = storedFindings.Single(f => f.AnalysisId == second.AnalysisId && f.Kind == FindingKind.Sast);
        Assert.NotNull(firstSast.SnippetHash);
        Assert.Equal(firstSast.SnippetHash, secondSast.SnippetHash);
        Assert.Equal(firstSast.ComplexityHash, secondSast.ComplexityHash);

        var firstSca = storedFindings.Single(f => f.AnalysisId == first.AnalysisId && f.Kind == FindingKind.Sca);
        var secondSca = storedFindings.Single(f => f.AnalysisId == second.AnalysisId && f.Kind == FindingKind.Sca);
        Assert.NotNull(firstSca.DependencyPathsHash);
        Assert.Equal(firstSca.DependencyPathsHash, secondSca.DependencyPathsHash);

        // HelpUri is still returned to callers from the rules plugins describe
        using var client = server.CreateClient(token);
        var listed = await client.GetFromJsonAsync<ProjectIssuesResponse>("/api/project/issues", TestContext.Current.CancellationToken);
        var listedSast = Assert.Single(listed!.Items, i => i.RuleId == "csharp/sql-injection");
        var listedSca = Assert.Single(listed.Items, i => i.RuleId == "GHSA-1234-5678");
        Assert.Equal("https://cwe.mitre.org/data/definitions/89.html", listedSast.HelpUri);
        Assert.Equal("https://osv.dev/vulnerability/GHSA-1234-5678", listedSca.HelpUri);

        var sastDetail = await client.GetFromJsonAsync<ProjectIssueDetail>($"/api/project/issues/{listedSast.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(snippet, sastDetail!.Snippet);
        Assert.Equal(complexity, sastDetail.Complexity);

        var scaDetail = await client.GetFromJsonAsync<ProjectIssueDetail>($"/api/project/issues/{listedSca.Id}", TestContext.Current.CancellationToken);
        Assert.Equal("express@4.0.0 > qs@1.0.0", string.Join(" > ", scaDetail!.DependencyPaths.Single()));
    }

    [Fact]
    public async Task Invalid_dependency_links_are_rejected()
    {
        var (_, token) = await server.CreateProjectAsync();
        var upload = Upload("main", "a1a1a1a") with
        {
            Dependencies = [new UploadedDependency(Ecosystem.Npm, "mkdirp", "0.5.1", true, "package-lock.json", [new("minimist", "")])],
        };
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync("/api/analyses", upload, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("dependencies[0].dependsOn", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Response_links_the_analysis_and_summarizes_new_and_fixed_issues()
    {
        var (_, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, Upload("main", "a1a1a1a", CriticalA, HighB, MediumC));
        Assert.Contains("First analysis of this project: its 3 issue(s) are the baseline.", first.Summary, StringComparison.Ordinal);

        var second = await UploadAsync(token, Upload("main", "b2b2b2b", CriticalA, MediumC, HighD));

        Assert.Equal(new Uri($"http://localhost/analyses/{second.AnalysisId}"), second.AnalysisUrl);
        Assert.StartsWith("### ❌ Lydius quality gate: failed", second.Summary, StringComparison.Ordinal);
        Assert.Contains("Compared with `main` @ `a1a1a1a`: **1 new**, 2 existing, 1 fixed.", second.Summary, StringComparison.Ordinal);
        Assert.Contains("#### New issues (1)", second.Summary, StringComparison.Ordinal);
        Assert.Contains("| 🟠 High | `D` | `package-lock.json` | Problem D |", second.Summary, StringComparison.Ordinal);
        Assert.Contains("<details><summary>Fixed issues (1)</summary>", second.Summary, StringComparison.Ordinal);
        Assert.Contains("| 🟠 High | `B` | `package-lock.json` | Problem B |", second.Summary, StringComparison.Ordinal);
        Assert.DoesNotContain("`A`", second.Summary, StringComparison.Ordinal); // existing issues are not listed
        Assert.EndsWith($"[Open the analysis in Lydius](http://localhost/analyses/{second.AnalysisId})\n", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Summary_counts_dismissed_issues_apart_and_does_not_list_them()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        await UploadAsync(token, Upload("main", "a1a1a1a", HighB));
        await UploadAsync(token, Upload("main", "b2b2b2b"));
        await using (var db = server.Database.CreateDbContext())
        {
            await db.Issues
                .Where(i => i.ProjectId == projectId && i.Fingerprint == HighB.Fingerprint)
                .ExecuteUpdateAsync(u => u.SetProperty(i => i.Status, IssueStatus.FalsePositive), TestContext.Current.CancellationToken);
        }

        var result = await UploadAsync(token, Upload("main", "c3c3c3c", HighB));

        Assert.StartsWith("### ✅ Lydius quality gate: passed", result.Summary, StringComparison.Ordinal);
        Assert.Contains("**0 new**, 0 existing, 0 fixed (1 dismissed, not counted).", result.Summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Problem B", result.Summary, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "a1a1a1a", "branch")]
    [InlineData("main", "xyz", "commitSha")]
    [InlineData("main", "a1a1a1a", "findings[0].fingerprint")]
    public async Task Invalid_uploads_are_rejected(string branch, string commit, string field)
    {
        var (_, token) = await server.CreateProjectAsync();
        var upload = Upload(branch, commit, field.StartsWith("findings", StringComparison.Ordinal) ? CriticalA with { Fingerprint = "nope" } : CriticalA);
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync("/api/analyses", upload, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    public static TheoryData<string> InvalidCode() =>
        ["endLine-before-line", "endLine-without-line", "snippet-line", "snippet-length", "paths-empty", "paths-too-many", "paths-no-name",
         "complexity-low", "complexity-max", "complexity-base", "complexity-calculation", "complexity-kind", "complexity-line", "complexity-column", "complexity-weight", "complexity-too-many"];

    [Theory]
    [MemberData(nameof(InvalidCode))]
    public async Task Invalid_lines_snippets_and_dependency_paths_are_rejected(string problem)
    {
        var (_, token) = await server.CreateProjectAsync();
        using var client = server.CreateClient(token);

        var response = await client.PostAsJsonAsync("/api/analyses", Upload("main", "a1a1a1a", InvalidFinding(problem)), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(InvalidField(problem), await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    private static UploadedFinding InvalidFinding(string problem) =>
        problem.StartsWith("complexity-", StringComparison.Ordinal)
            ? CriticalA with { Complexity = InvalidComplexity(problem) }
            : problem switch
            {
                "endLine-before-line" => CriticalA with { Line = 5, EndLine = 4 },
                "endLine-without-line" => CriticalA with { Line = null, EndLine = 4 },
                "snippet-line" => CriticalA with { Line = 1, Snippet = new CodeSnippet(0, "x") },
                "paths-empty" => CriticalA with { DependencyPaths = [[]] },
                "paths-too-many" => CriticalA with
                {
                    DependencyPaths = [.. Enumerable.Repeat<IReadOnlyList<PackageRef>>([new PackageRef("a", "1.0.0")], PackageRef.MaxPathsPerFinding + 1)],
                },
                "paths-no-name" => CriticalA with { DependencyPaths = [[new PackageRef(" ", "1.0.0")]] },
                "snippet-length" => CriticalA with { Line = 1, Snippet = new CodeSnippet(1, new string('x', CodeSnippet.MaxLength + 1)) },
                _ => throw new ArgumentOutOfRangeException(nameof(problem)),
            };

    private static ComplexityBreakdown InvalidComplexity(string problem) => problem switch
    {
        "complexity-low" => new ComplexityBreakdown(0, 15, []),
        "complexity-max" => new ComplexityBreakdown(2, -1, [new("if", 1)]),
        "complexity-base" => new ComplexityBreakdown(2, 1, [new("if", 1)], Base: 2),
        "complexity-calculation" => new ComplexityBreakdown(2, 1, [new("if", 1)], Calculation: " "),
        "complexity-kind" => new ComplexityBreakdown(2, 1, [new(" ", 1)]),
        "complexity-line" => new ComplexityBreakdown(2, 1, [new("if", 0)]),
        "complexity-column" => new ComplexityBreakdown(2, 1, [new("if", 1, 0)]),
        "complexity-weight" => new ComplexityBreakdown(2, 1, [new("if", 1, 1, 0)]),
        "complexity-too-many" => new ComplexityBreakdown(
            ComplexityBreakdown.MaxPoints + 2,
            15,
            [.. Enumerable.Repeat(new ComplexityPoint("if", 1, 1), ComplexityBreakdown.MaxPoints + 1)]),
        _ => throw new ArgumentOutOfRangeException(nameof(problem)),
    };

    /// <summary>The field the upload's errors name for an <see cref="InvalidCode"/> problem.</summary>
    private static string InvalidField(string problem) => problem.Split('-')[0] switch
    {
        "snippet" => "findings[0].snippet",
        "paths" => "findings[0].dependencyPaths",
        "complexity" => "findings[0].complexity",
        _ => "findings[0].endLine",
    };

    [Fact]
    public async Task Concurrent_uploads_to_a_new_branch_all_succeed()
    {
        var (_, token) = await server.CreateProjectAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => UploadAsync(token, Upload("main", $"a{i}a{i}a{i}a", CriticalA))));

        Assert.Equal(5, results.Select(r => r.AnalysisId).Distinct().Count());
        Assert.Single(results, r => r.BaselineAnalysisId is null);
    }

    private async Task<AnalysisUploadResponse> UploadAsync(string token, AnalysisUploadRequest upload)
    {
        using var client = server.CreateClient(token);
        var response = await client.PostAsJsonAsync("/api/analyses", upload, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(TestContext.Current.CancellationToken))!;
    }

    private static AnalysisUploadRequest Upload(string branch, string commit, params UploadedFinding[] findings) =>
        new(branch, commit, findings, []);

    private static UploadedFinding Finding(string ruleId, Severity severity) => new(
        ruleId,
        FindingKind.Sca,
        severity,
        $"Problem {ruleId}",
        "package-lock.json",
        Line: null,
        Fingerprint.Compute(ruleId, "package-lock.json", "npm:pkg", null).Value,
        HelpUri: null);
}
