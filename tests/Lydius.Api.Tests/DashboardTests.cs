using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Testing;

namespace Lydius.Api.Tests;

public sealed class DashboardTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Projects_list_shows_the_latest_main_analysis()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        var (id, token) = await server.CreateProjectAsync(name);
        await UploadAsync(token, "main", "a1a1a1a", Finding("A", Severity.High, FindingKind.Sast));
        var latest = await UploadAsync(token, "main", "b2b2b2b", Finding("A", Severity.High, FindingKind.Sast), Finding("B", Severity.Critical, FindingKind.Sast));
        await UploadAsync(token, "feature/x", "c3c3c3c");

        using var client = await ReaderAsync();
        var projects = await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct);

        var project = Assert.Single(projects!, p => p.Name == name);
        Assert.Equal((id, "main", 2), (project.Id, project.MainBranch, project.BranchCount));
        Assert.NotNull(project.LatestMainAnalysis);
        Assert.Equal(latest.AnalysisId, project.LatestMainAnalysis.Id);
        Assert.Equal((GateStatus.Failed, 1, 1, 0), (project.LatestMainAnalysis.Gate, project.LatestMainAnalysis.NewIssues, project.LatestMainAnalysis.ExistingIssues, project.LatestMainAnalysis.FixedIssues));
        Assert.Equal(
            [(Severity.Critical, 1), (Severity.High, 1)],
            project.Severities!.Select(s => (s.Severity, s.Count)));
        Assert.Single(project.Kinds!);
        Assert.Equal(2, project.Kinds![0].Count);
        Assert.Equal([1, 2], project.MainTrend!.Select(t => t.OpenIssues));
        Assert.Equal(latest.AnalysisId, project.MainTrend![1].AnalysisId);
        Assert.Equal(0, project.ActiveMergeRequestCount);
    }

    [Fact]
    public async Task Projects_without_analyses_have_no_latest_analysis()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        await server.CreateProjectAsync(name);

        using var client = await ReaderAsync();
        var projects = await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct);

        var project = Assert.Single(projects!, p => p.Name == name);
        Assert.Equal(0, project.BranchCount);
        Assert.Null(project.LatestMainAnalysis);
        Assert.Empty(project.Severities!);
        Assert.Empty(project.Kinds!);
        Assert.Empty(project.MainTrend!);
        Assert.Equal(0, project.ActiveMergeRequestCount);
    }

    [Fact]
    public async Task Project_detail_lists_main_first_then_most_recent_branches()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "feature/old", "a1a1a1a");
        await UploadAsync(token, "main", "b2b2b2b");
        await UploadAsync(token, "main", "c3c3c3c");
        var newest = await UploadAsync(token, "feature/new", "d4d4d4d");

        using var client = await ReaderAsync();
        var detail = await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct);

        Assert.Equal(["main", "feature/new", "feature/old"], detail!.Branches.Select(b => b.Name));
        Assert.Equal([true, false, false], detail.Branches.Select(b => b.IsMain));
        Assert.Equal([2, 1, 1], detail.Branches.Select(b => b.AnalysisCount));
        Assert.Equal(newest.AnalysisId, detail.Branches[1].LatestAnalysis!.Id);
        Assert.Equal("c3c3c3c", detail.Branches[0].LatestAnalysis!.CommitSha);
    }

    [Fact]
    public async Task Unknown_ids_are_not_found()
    {
        using var client = await ReaderAsync();
        var missing = Guid.NewGuid();

        foreach (var path in new[]
        {
            $"/api/projects/{missing}", $"/api/branches/{missing}/analyses",
            $"/api/projects/{missing}/merge-requests", $"/api/projects/{missing}/merge-requests/999",
            $"/api/projects/{missing}/merge-requests/999/analyses", $"/api/projects/{missing}/merge-requests/999/trend",
            $"/api/analyses/{missing}", $"/api/analyses/{missing}/findings", $"/api/analyses/{missing}/findings/1",
            $"/api/analyses/{missing}/dependencies", $"/api/analyses/{missing}/fixed", $"/api/branches/{missing}/trend",
        })
        {
            var response = await client.GetAsync(new Uri(path, UriKind.Relative), Ct);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, path);
        }
    }

    [Fact]
    public async Task Project_detail_filters_inactive_branches_keeps_main_and_requested_branch_and_honors_includeAllBranches()
    {
        var name = $"window-{Guid.NewGuid():N}";
        var (id, token) = await server.CreateProjectAsync(name);
        var mainOld = await UploadAsync(token, "main", "a1a1a1a");
        var oldBranch = await UploadAsync(token, "feature/old", "b2b2b2b");
        var olderBranch = await UploadAsync(token, "feature/older", "c3c3c3c");
        await UploadAsync(token, "feature/recent", "d4d4d4d");

        await server.BackdateAsync(mainOld.AnalysisId, days: 40);
        await server.BackdateAsync(oldBranch.AnalysisId, days: 40);
        await server.BackdateAsync(olderBranch.AnalysisId, days: 45);

        using var client = await ReaderAsync();
        var filtered = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        Assert.Equal(["main", "feature/recent"], filtered.Branches.Select(b => b.Name));
        Assert.Equal(4, filtered.TotalBranchCount);
        Assert.Equal(30, filtered.EffectiveBranchWindowDays);

        var summary = Assert.Single((await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct))!, p => p.Id == id);
        Assert.Equal((4, 2), (summary.BranchCount, summary.ActiveBranchCount));

        var deepLinked = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}?branch=feature/old", Ct))!;
        Assert.Equal(["main", "feature/recent", "feature/old"], deepLinked.Branches.Select(b => b.Name));

        var allBranches = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}?includeAllBranches=true", Ct))!;
        Assert.Equal(4, allBranches.Branches.Count);

        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { activeBranchWindowDays = 0 }, Ct);

        var projectOverride = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
        Assert.Equal(4, projectOverride.Branches.Count);
        Assert.Equal(0, projectOverride.EffectiveBranchWindowDays);
        var overrideSummary = Assert.Single((await client.GetFromJsonAsync<List<ProjectSummary>>("/api/projects", Ct))!, p => p.Id == id);
        Assert.Equal(4, overrideSummary.ActiveBranchCount);
    }

    [Fact]
    public async Task Merge_requests_endpoints_list_filter_and_paginate_runs_and_trend()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", Finding("A", Severity.Low));
        await UploadAsync(token, "develop", "d1d1d1d", Finding("A", Severity.Low));

        using var uploader = server.CreateClient(token);
        var oldMrResponse = await uploader.PostAsJsonAsync(
            "/api/analyses",
            new AnalysisUploadRequest("feature/old-mr", "e1e1e1e", [Finding("A", Severity.Low)], [], MergeRequest: new("5", "develop", "Old MR", "https://github.com/acme/app/pull/5")),
            Ct);
        Assert.Equal(HttpStatusCode.Created, oldMrResponse.StatusCode);
        var oldMr = (await oldMrResponse.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;
        await server.BackdateAsync(oldMr.AnalysisId, days: 40);

        var mr1 = await uploader.PostAsJsonAsync(
            "/api/analyses",
            new AnalysisUploadRequest("feature/auth", "f1f1f1f", [Finding("A", Severity.Low), Finding("B", Severity.High)], [], MergeRequest: new("10", "main", "Add auth", "https://github.com/acme/app/pull/10")),
            Ct);
        Assert.Equal(HttpStatusCode.Created, mr1.StatusCode);
        var mr2 = await uploader.PostAsJsonAsync(
            "/api/analyses",
            new AnalysisUploadRequest("feature/auth", "f2f2f2f", [Finding("A", Severity.Low), Finding("B", Severity.High), Finding("C", Severity.Critical)], [], MergeRequest: new("10", "main", "Add auth", "https://github.com/acme/app/pull/10")),
            Ct);
        Assert.Equal(HttpStatusCode.Created, mr2.StatusCode);

        using var client = await ReaderAsync();
        var active = (await client.GetFromJsonAsync<MergeRequestList>($"/api/projects/{id}/merge-requests", Ct))!;
        Assert.Equal(2, active.TotalCount);
        Assert.Equal(30, active.EffectiveWindowDays);
        var mr10 = Assert.Single(active.Items);
        Assert.Equal(("10", "feature/auth", "main", "Add auth", "https://github.com/acme/app/pull/10", 2), (mr10.Id, mr10.SourceBranch, mr10.TargetBranch, mr10.Title, mr10.Url, mr10.AnalysisCount));

        var all = (await client.GetFromJsonAsync<MergeRequestList>($"/api/projects/{id}/merge-requests?includeAll=true", Ct))!;
        Assert.Equal(["10", "5"], all.Items.Select(m => m.Id));

        var detail = (await client.GetFromJsonAsync<MergeRequestSummary>($"/api/projects/{id}/merge-requests/10", Ct))!;
        Assert.Equal("f2f2f2f", detail.LatestAnalysis.CommitSha);

        var runsPage = (await client.GetFromJsonAsync<PagedResult<AnalysisSummary>>($"/api/projects/{id}/merge-requests/10/analyses?page=1&pageSize=1", Ct))!;
        Assert.Equal(2, runsPage.Total);
        Assert.Equal("f2f2f2f", Assert.Single(runsPage.Items).CommitSha);

        var trend = (await client.GetFromJsonAsync<List<TrendPoint>>($"/api/projects/{id}/merge-requests/10/trend?limit=10", Ct))!;
        Assert.Equal(["f1f1f1f", "f2f2f2f"], trend.Select(t => t.Analysis.CommitSha));

        var missing = await client.GetAsync(new Uri($"/api/projects/{id}/merge-requests/999", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Branch_history_is_newest_first_and_paged()
    {
        var (id, token) = await server.CreateProjectAsync();
        for (var i = 0; i < 5; i++)
        {
            await UploadAsync(token, "main", $"c{i}c{i}c{i}c");
        }

        using var client = await ReaderAsync();
        var branchId = (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!.Branches.Single().Id;
        var page = await client.GetFromJsonAsync<PagedResult<AnalysisSummary>>($"/api/branches/{branchId}/analyses?page=2&pageSize=2", Ct);

        Assert.Equal((5, 2, 2), (page!.Total, page.Page, page.PageSize));
        Assert.Equal(["c2c2c2c", "c1c1c1c"], page.Items.Select(a => a.CommitSha));
    }

    [Fact]
    public async Task Analysis_detail_names_the_project_and_the_baseline()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        var (id, token) = await server.CreateProjectAsync(name);
        var main = await UploadAsync(token, "main", "a1a1a1a");
        var pr = await UploadAsync(token, "feature/x", "b2b2b2b");

        using var client = await ReaderAsync();
        var detail = await client.GetFromJsonAsync<AnalysisDetail>($"/api/analyses/{pr.AnalysisId}", Ct);

        Assert.Equal((id, name), (detail!.ProjectId, detail.ProjectName));
        Assert.Equal(("feature/x", "b2b2b2b"), (detail.Analysis.BranchName, detail.Analysis.CommitSha));
        Assert.Equal(main.AnalysisId, detail.Analysis.BaselineAnalysisId);
        Assert.Equal(("main", "a1a1a1a"), (detail.BaselineBranch, detail.BaselineCommitSha));
    }

    [Fact]
    public async Task Findings_are_new_first_then_most_severe_with_facets()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var page = await GetFindingsAsync(analysisId, "");

        Assert.Equal(4, page.Total);
        Assert.Equal(["NEW-MED", "OLD-CRIT", "OLD-HIGH", "OLD-LOW"], page.Items.Select(f => f.RuleId));
        Assert.Equal([true, false, false, false], page.Items.Select(f => f.IsNew));
        Assert.Equal(
            [(Severity.Critical, 1), (Severity.High, 1), (Severity.Medium, 1), (Severity.Low, 1)],
            page.Facets.Severities.Select(s => (s.Severity, s.Count)));
        Assert.Equal(4, page.Facets.Rules.Count);
        Assert.Equal((1, 4), (page.Facets.NewCount, page.Facets.Total));
    }

    [Fact]
    public async Task Findings_filter_by_severity_rule_and_new_only_without_changing_facets()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var bySeverity = await GetFindingsAsync(analysisId, "?severity=Critical&severity=High");
        var byRule = await GetFindingsAsync(analysisId, "?ruleId=OLD-LOW");
        var newOnly = await GetFindingsAsync(analysisId, "?newOnly=true");
        var paged = await GetFindingsAsync(analysisId, "?pageSize=3&page=2");

        Assert.Equal(["OLD-CRIT", "OLD-HIGH"], bySeverity.Items.Select(f => f.RuleId));
        Assert.Equal(["OLD-LOW"], byRule.Items.Select(f => f.RuleId));
        Assert.Equal(["NEW-MED"], newOnly.Items.Select(f => f.RuleId));
        Assert.Equal(4, paged.Total);
        Assert.Equal(["OLD-LOW"], paged.Items.Select(f => f.RuleId));
        Assert.Equal(4, bySeverity.Facets.Total);
    }

    [Fact]
    public async Task Findings_search_text_and_sort_by_rule_or_location()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var search = await GetFindingsAsync(analysisId, "?q=old-hi");
        var byRule = await GetFindingsAsync(analysisId, "?sort=rule");
        var byLocation = await GetFindingsAsync(analysisId, "?sort=location");
        var nothing = await GetFindingsAsync(analysisId, "?q=%25");

        Assert.Equal(["OLD-HIGH"], search.Items.Select(f => f.RuleId));
        Assert.Equal(byRule.Items.Select(f => f.RuleId).Order(StringComparer.Ordinal), byRule.Items.Select(f => f.RuleId));
        Assert.Empty(nothing.Items);
        Assert.Equal(
            byLocation.Items.Select(f => f.FilePath).Order(StringComparer.Ordinal),
            byLocation.Items.Select(f => f.FilePath));
    }

    [Fact]
    public async Task Findings_carry_their_rule_group_with_a_fallback_for_dependency_advisories()
    {
        var analysisId = await AnalysisWithFindingsAsync();

        var page = await GetFindingsAsync(analysisId, "");

        Assert.All(page.Items, f => Assert.Equal("Dependencies", f.RuleGroup));
        Assert.All(page.Facets.Rules, r => Assert.Equal("Dependencies", r.Group));
    }

    [Fact]
    public async Task Findings_read_from_eslint_reports_are_kept_and_grouped_as_eslint()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysisId = (await UploadAsync(token, "main", "e5e5e5e",
            Finding("eslint/@typescript-eslint/no-explicit-any", Severity.Low, FindingKind.Sast),
            Finding("csharp/x", Severity.Low, FindingKind.Sast))).AnalysisId;

        var page = await GetFindingsAsync(analysisId, "");
        var byGroup = await GetFindingsAsync(analysisId, "?groupBy=ruleGroup&group=ESLint");

        Assert.Equal("ESLint", page.Items.Single(f => f.RuleId.StartsWith("eslint/", StringComparison.Ordinal)).RuleGroup);
        Assert.Equal("ESLint", page.Facets.Rules.Single(r => r.RuleId == "eslint/@typescript-eslint/no-explicit-any").Group);
        Assert.Equal(["eslint/@typescript-eslint/no-explicit-any"], byGroup.Items.Select(f => f.RuleId));
    }

    [Fact]
    public async Task Compiler_errors_and_warnings_are_kept_and_grouped_as_compiler()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysisId = (await UploadAsync(token, "main", "c5c5c5c",
            Finding("compiler/CS0618", Severity.Low, FindingKind.Sast),
            Finding("csharp/x", Severity.Low, FindingKind.Sast))).AnalysisId;

        var byGroup = await GetFindingsAsync(analysisId, "?groupBy=ruleGroup&group=Compiler");

        Assert.Equal(("compiler/CS0618", "Compiler"), (Assert.Single(byGroup.Items).RuleId, byGroup.Items[0].RuleGroup));
    }

    [Fact]
    public async Task Grouped_findings_list_every_group_over_the_whole_result_and_open_one_group_at_a_time()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysisId = (await UploadAsync(token, "main", "a1a1a1a",
            Finding("csharp/x", Severity.Low, FindingKind.Sast), Finding("csharp/x", Severity.High, FindingKind.Sast),
            Finding("secrets/y", Severity.Critical, FindingKind.Secret), Finding("OSV-1", Severity.Medium))).AnalysisId;

        var byRule = await GetFindingsAsync(analysisId, "?groupBy=rule&pageSize=1");
        var byGroup = await GetFindingsAsync(analysisId, "?groupBy=ruleGroup");
        var bySeverity = await GetFindingsAsync(analysisId, "?groupBy=severity&q=x");
        var open = await GetFindingsAsync(analysisId, "?groupBy=ruleGroup&group=Other");
        var secrets = await GetFindingsAsync(analysisId, "?groupBy=ruleGroup&group=Secrets");
        var oneRule = await GetFindingsAsync(analysisId, "?groupBy=rule&group=csharp/x&sort=location");
        var oneSeverity = await GetFindingsAsync(analysisId, "?groupBy=severity&group=High");
        var byFile = await GetFindingsAsync(analysisId, "?groupBy=file");
        var oneFile = await GetFindingsAsync(analysisId, "?groupBy=file&group=" + byFile.Groups![0].Key);
        var unknownSeverity = await GetFindingsAsync(analysisId, "?groupBy=severity&group=Bogus");

        // Every group is listed whatever the page size; the list itself holds no findings until a group is opened.
        Assert.Empty(byRule.Items);
        Assert.Equal(4, byRule.Total);
        Assert.Equal(
            [("secrets/y", 1, Severity.Critical), ("csharp/x", 2, Severity.High), ("OSV-1", 1, Severity.Medium)],
            byRule.Groups!.Select(g => (g.Key, g.Count, g.Worst)));
        Assert.Equal(["Secrets", "Dependencies", "Other"], byGroup.Groups!.Select(g => g.Key));
        Assert.Equal(["High", "Low"], bySeverity.Groups!.Select(g => g.Key));
        Assert.Equal(2, open.Items.Count);
        Assert.Null(open.Groups);
        Assert.Equal(["secrets/y"], secrets.Items.Select(f => f.RuleId));
        Assert.Equal(2, oneRule.Total);
        Assert.Equal(["csharp/x"], oneSeverity.Items.Select(f => f.RuleId));
        Assert.Equal(4, byFile.Groups!.Sum(g => g.Count));
        Assert.Equal(byFile.Groups![0].Count, oneFile.Total);
        Assert.Empty(unknownSeverity.Items);
    }

    [Fact]
    public async Task Auto_grouping_leaves_short_lists_flat_and_groups_long_ones_by_rule_group()
    {
        var (_, token) = await server.CreateProjectAsync();
        var shortList = (await UploadAsync(token, "main", "a1a1a1a", Finding("csharp/x", Severity.Low, FindingKind.Sast))).AnalysisId;
        UploadedFinding[] many = [.. Enumerable.Range(0, 16).Select(i => Finding($"csharp/r{i}", Severity.Low, FindingKind.Sast))];
        var longList = (await UploadAsync(token, "main", "b2b2b2b", many)).AnalysisId;

        var flat = await GetFindingsAsync(shortList, "?groupBy=auto");
        var grouped = await GetFindingsAsync(longList, "?groupBy=auto");
        var opened = await GetFindingsAsync(longList, "?groupBy=auto&group=Other&pageSize=5");

        Assert.Equal(("none", null, 1), (flat.GroupedBy, flat.Groups, flat.Items.Count));
        Assert.Equal(("ruleGroup", 16, 0), (grouped.GroupedBy, grouped.Groups!.Single().Count, grouped.Items.Count));
        Assert.Equal((16, 5), (opened.Total, opened.Items.Count));
    }

    [Fact]
    public async Task Findings_with_the_same_rule_and_message_come_together_as_one_repeated_issue()
    {
        var (_, token) = await server.CreateProjectAsync();
        var analysisId = (await UploadAsync(token, "main", "c3c3c3c",
            CodeFinding("csharp/async", "Blocks.", "src/c.cs"),
            CodeFinding("csharp/x", "Other rule.", "src/b.cs"),
            CodeFinding("csharp/async", "Blocks.", "src/a.cs"),
            CodeFinding("csharp/async", "Blocks elsewhere.", "src/b.cs"),
            CodeFinding("csharp/async", "Blocks.", "src/b.cs"))).AnalysisId;

        var all = await GetFindingsAsync(analysisId, "");
        var firstPage = await GetFindingsAsync(analysisId, "?pageSize=2");
        var secondPage = await GetFindingsAsync(analysisId, "?pageSize=2&page=2");
        var byRule = await GetFindingsAsync(analysisId, "?sort=rule");
        var byLocation = await GetFindingsAsync(analysisId, "?sort=location");
        var oneFile = await GetFindingsAsync(analysisId, "?groupBy=file&group=src/a.cs");

        // The repeated issue's places are next to each other, in path order, and share one key and the whole count
        // (messages follow the database's collation).
        Assert.Equal(
            [("Blocks elsewhere.", "src/b.cs"), ("Blocks.", "src/a.cs"), ("Blocks.", "src/b.cs"), ("Blocks.", "src/c.cs"), ("Other rule.", "src/b.cs")],
            all.Items.Select(f => (f.Message, f.FilePath)));
        var repeat = all.Items[1].Repeat;
        Assert.NotNull(repeat);
        Assert.Equal(3, repeat.Count);
        Assert.Equal([null, repeat, repeat, repeat, null], all.Items.Select(f => f.Repeat));
        Assert.Equal(repeat.NewCount, all.Items.Skip(1).Take(3).Count(f => f.IsNew));

        // A page counts over the whole list, and the key stays the same from page to page.
        Assert.Equal([null, repeat], firstPage.Items.Select(f => f.Repeat));
        Assert.Equal(repeat, secondPage.Items[0].Repeat);
        Assert.Equal(3, byRule.Items.Count(f => f.Repeat is { Count: 3 }));

        // By location the places are apart, and a group counts only its own findings.
        Assert.All(byLocation.Items, f => Assert.Null(f.Repeat));
        Assert.Null(oneFile.Items.Single().Repeat);
    }

    private static UploadedFinding CodeFinding(string ruleId, string message, string filePath) => new(
        ruleId, FindingKind.Sast, Severity.Low, message, filePath, Line: 3,
        Fingerprint.Compute(ruleId, filePath, message, null).Value, HelpUri: null);

    [Fact]
    public async Task Grouping_rejects_an_unknown_kind_of_group()
    {
        var analysisId = await AnalysisWithFindingsAsync();
        using var client = await ReaderAsync();

        var response = await client.GetAsync(new Uri($"/api/analyses/{analysisId}/findings?groupBy=bogus", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Findings_reject_unknown_severities()
    {
        var analysisId = await AnalysisWithFindingsAsync();
        using var client = await ReaderAsync();

        var response = await client.GetAsync(new Uri($"/api/analyses/{analysisId}/findings?severity=Bogus", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Fixed_lists_the_baseline_findings_the_analysis_no_longer_reports()
    {
        var (_, token) = await server.CreateProjectAsync();
        var first = await UploadAsync(token, "main", "a1a1a1a",
            Finding("KEPT", Severity.Critical), Finding("GONE-LOW", Severity.Low), Finding("GONE-HIGH", Severity.High), Finding("GONE-MED", Severity.Medium));
        var second = await UploadAsync(token, "main", "b2b2b2b", Finding("KEPT", Severity.Critical), Finding("NEW", Severity.High));
        var baselineIds = (await GetFindingsAsync(first.AnalysisId, "")).Items.ToDictionary(f => f.RuleId, f => f.Id);

        using var client = await ReaderAsync();
        var page = (await client.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{second.AnalysisId}/fixed", Ct))!;
        var paged = (await client.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{second.AnalysisId}/fixed?pageSize=2&page=2", Ct))!;
        var firstFixed = (await client.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{first.AnalysisId}/fixed", Ct))!;

        Assert.Equal(3, second.FixedIssues);
        Assert.Equal(3, page.Total);
        Assert.Equal(["GONE-HIGH", "GONE-MED", "GONE-LOW"], page.Items.Select(f => f.RuleId));
        Assert.Equal([baselineIds["GONE-HIGH"], baselineIds["GONE-MED"], baselineIds["GONE-LOW"]], page.Items.Select(f => f.Id));
        Assert.All(page.Items, f => Assert.False(f.IsNew));
        Assert.Equal(3, paged.Total);
        Assert.Equal(["GONE-LOW"], paged.Items.Select(f => f.RuleId));
        Assert.Equal(0, firstFixed.Total);
        Assert.Empty(firstFixed.Items);
    }

    [Fact]
    public async Task Fixed_can_be_narrowed_to_one_category()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a",
            Finding("GONE-DEPENDENCY", Severity.High), Finding("GONE-CODE", Severity.High, FindingKind.Sast));
        var second = await UploadAsync(token, "main", "b2b2b2b");

        using var client = await ReaderAsync();
        async Task<IEnumerable<string>> FixedAsync(string query) =>
            (await client.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{second.AnalysisId}/fixed?{query}", Ct))!.Items.Select(f => f.RuleId);

        Assert.Equal(["GONE-DEPENDENCY"], await FixedAsync("kind=Sca"));
        Assert.Equal(["GONE-CODE"], await FixedAsync("kind=Sast&kind=Secret&hotspot=false&codeSmell=false"));
        Assert.Empty(await FixedAsync("kind=Sast&hotspot=true"));
    }

    [Fact]
    public async Task Existing_only_lists_the_findings_the_baseline_already_had()
    {
        var (_, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", Finding("KEPT", Severity.High));
        var second = await UploadAsync(token, "main", "b2b2b2b", Finding("KEPT", Severity.High), Finding("ADDED", Severity.High));

        var existing = await GetFindingsAsync(second.AnalysisId, "?existingOnly=true");

        Assert.Equal(["KEPT"], existing.Items.Select(f => f.RuleId));
        Assert.Equal(1, existing.Total);
    }

    [Fact]
    public async Task Fixed_leaves_out_rules_the_project_turned_off()
    {
        var (id, token) = await server.CreateProjectAsync();
        await UploadAsync(token, "main", "a1a1a1a", Finding("GONE", Severity.High));
        var second = await UploadAsync(token, "main", "b2b2b2b");
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        await admin.PatchAsJsonAsync($"/api/admin/projects/{id}", new { ruleStates = new Dictionary<string, string> { [RuleCatalog.VulnerableDependencyId] = "Disabled" } }, Ct);

        using var client = await ReaderAsync();
        var page = (await client.GetFromJsonAsync<PagedResult<FindingItem>>($"/api/analyses/{second.AnalysisId}/fixed", Ct))!;

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Finding_detail_has_the_snippet_lines_and_the_analysis()
    {
        var name = $"dash-{Guid.NewGuid():N}";
        var (projectId, token) = await server.CreateProjectAsync(name);
        var complexity = new ComplexityBreakdown(4, 2, [new("if", 10, 5), new("&&", 10, 12), new("while", 12, 5)]);
        var sql = Finding("csharp/sql-injection", Severity.High) with
        {
            Kind = FindingKind.Sast,
            FilePath = "src/Db.cs",
            Line = 12,
            EndLine = 13,
            Snippet = new CodeSnippet(8, "line 8\nline 9\nline 10\nline 11\nvar sql = \"SELECT \" +\n    name;\nline 14"),
            Complexity = complexity,
        };
        IReadOnlyList<IReadOnlyList<PackageRef>> paths =
        [
            [new PackageRef("express", "4.17.0"), new PackageRef("qs", "6.5.0")],
            [new PackageRef("My.Library", null), new PackageRef("qs", "6.5.0")],
        ];
        var upload = await UploadAsync(token, "main", "a1a1a1a", sql, Finding("GHSA-1", Severity.Low) with { DependencyPaths = paths });

        using var client = await ReaderAsync();
        var items = (await client.GetFromJsonAsync<FindingsPage>($"/api/analyses/{upload.AnalysisId}/findings", Ct))!.Items;
        var detail = await client.GetFromJsonAsync<FindingDetail>(
            $"/api/analyses/{upload.AnalysisId}/findings/{items.Single(f => f.RuleId == "csharp/sql-injection").Id}", Ct);
        var sca = await client.GetFromJsonAsync<FindingDetail>(
            $"/api/analyses/{upload.AnalysisId}/findings/{items.Single(f => f.RuleId == "GHSA-1").Id}", Ct);

        Assert.Equal(("csharp/sql-injection", "src/Db.cs", 12, 13), (detail!.Finding.RuleId, detail.Finding.FilePath, detail.Finding.Line, detail.EndLine));
        Assert.Equal(sql.Snippet, detail.Snippet);
        Assert.Equal(complexity, detail.Complexity);
        Assert.Equal((upload.AnalysisId, "main", projectId, name), (detail.Analysis.Id, detail.Analysis.BranchName, detail.ProjectId, detail.ProjectName));
        Assert.Empty(detail.DependencyPaths);
        Assert.Null(sca!.Snippet);
        Assert.Null(sca.EndLine);
        Assert.Null(sca.Complexity);
        Assert.Equal(paths, sca.DependencyPaths);
    }

    [Fact]
    public async Task Finding_detail_is_not_found_under_another_analysis()
    {
        var analysisId = await AnalysisWithFindingsAsync();
        var other = await AnalysisWithFindingsAsync();
        var findingId = (await GetFindingsAsync(analysisId, "")).Items[0].Id;

        using var client = await ReaderAsync();
        var response = await client.GetAsync(new Uri($"/api/analyses/{other}/findings/{findingId}", UriKind.Relative), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reads_need_a_signed_in_user_or_the_admin_key()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        var analysisId = (await UploadAsync(token, "main", "a1a1a1a", Finding("A", Severity.Low))).AnalysisId;
        var branchId = (await GetProjectAsync(projectId)).Branches.Single().Id;
        var findingId = (await GetFindingsAsync(analysisId, "")).Items.Single().Id;
        string[] paths =
        [
            "/api/projects", $"/api/projects/{projectId}", $"/api/branches/{branchId}/analyses",
            $"/api/analyses/{analysisId}", $"/api/analyses/{analysisId}/findings", $"/api/analyses/{analysisId}/findings/{findingId}",
            $"/api/analyses/{analysisId}/dependencies", $"/api/analyses/{analysisId}/fixed",
            "/api/overview", $"/api/branches/{branchId}/trend",
        ];

        using var anonymous = server.CreateClient(bearerToken: null);
        using var project = server.CreateClient(token);
        using var wrongKey = server.CreateClient("not-the-admin-key");
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        using var member = await ReaderAsync();

        foreach (var path in paths)
        {
            var uri = new Uri(path, UriKind.Relative);
            Assert.True((await anonymous.GetAsync(uri, Ct)).StatusCode == HttpStatusCode.Unauthorized, $"anonymous {path}");
            Assert.True((await project.GetAsync(uri, Ct)).StatusCode == HttpStatusCode.Unauthorized, $"project token {path}");
            Assert.True((await wrongKey.GetAsync(uri, Ct)).StatusCode == HttpStatusCode.Unauthorized, $"wrong key {path}");
            Assert.True((await admin.GetAsync(uri, Ct)).StatusCode == HttpStatusCode.OK, $"admin key {path}");
            Assert.True((await member.GetAsync(uri, Ct)).StatusCode == HttpStatusCode.OK, $"signed in {path}");
        }
    }

    [Fact]
    public async Task Dependencies_link_to_their_children_and_the_advisories_affecting_them()
    {
        var (_, token) = await server.CreateProjectAsync();
        UploadedDependency[] dependencies =
        [
            new(Ecosystem.Npm, "mkdirp", "0.5.1", true, "web/package-lock.json", [new("minimist", "0.0.8"), new("not-installed", "1.0.0")]),
            new(Ecosystem.Npm, "minimist", "0.0.8", false, "web/package-lock.json"),
            new(Ecosystem.NuGet, "Newtonsoft.Json", "12.0.3", true, "api/packages.lock.json", [new("system.text.json", "8.0.0")]),
            new(Ecosystem.NuGet, "System.Text.Json", "8.0.0", false, "api/packages.lock.json"),
            new(Ecosystem.NuGet, "minimist", "0.0.8", true, "api/packages.lock.json"), // same key, other lockfile: not linked
        ];
        UploadedFinding[] findings =
        [
            ScaFinding("GHSA-low", Severity.Low, "web/package-lock.json", "minimist", "0.0.8"),
            ScaFinding("GHSA-crit", Severity.Critical, "web/package-lock.json", "minimist", "0.0.8", "1.2.5"),
            ScaFinding("GHSA-json", Severity.High, "api/packages.lock.json", "newtonsoft.json", "12.0.3"),
        ];
        using var upload = server.CreateClient(token);
        var response = await upload.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest("main", "a1a1a1a", findings, dependencies), Ct);
        var analysisId = (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!.AnalysisId;

        using var client = await ReaderAsync();
        var list = (await client.GetFromJsonAsync<DependencyList>($"/api/analyses/{analysisId}/dependencies", Ct))!;

        Assert.True(list.HasGraph);
        Assert.Equal(
            ["api/packages.lock.json minimist", "api/packages.lock.json Newtonsoft.Json", "api/packages.lock.json System.Text.Json",
             "web/package-lock.json minimist", "web/package-lock.json mkdirp"],
            list.Items.Select(d => $"{d.ManifestPath} {d.Name}"));
        var byName = list.Items.ToDictionary(d => $"{d.ManifestPath} {d.Name}");
        Assert.Equal([byName["web/package-lock.json minimist"].Id], byName["web/package-lock.json mkdirp"].DependsOn);
        Assert.Equal([byName["api/packages.lock.json System.Text.Json"].Id], byName["api/packages.lock.json Newtonsoft.Json"].DependsOn);
        Assert.Equal(["GHSA-crit", "GHSA-low"], byName["web/package-lock.json minimist"].Advisories.Select(a => a.Id));
        Assert.Equal(Severity.Critical, byName["web/package-lock.json minimist"].Advisories[0].Severity);
        Assert.Equal(["GHSA-json"], byName["api/packages.lock.json Newtonsoft.Json"].Advisories.Select(a => a.Id));
        Assert.Empty(byName["api/packages.lock.json minimist"].Advisories);
    }

    [Fact]
    public async Task Dependencies_from_older_clis_have_no_graph()
    {
        var (_, token) = await server.CreateProjectAsync();
        using var upload = server.CreateClient(token);
        var response = await upload.PostAsJsonAsync(
            "/api/analyses",
            new AnalysisUploadRequest("main", "a1a1a1a", [], [new UploadedDependency(Ecosystem.Npm, "lodash", "4.17.20", true, "package-lock.json")]),
            Ct);
        var analysisId = (await response.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!.AnalysisId;

        using var client = await ReaderAsync();
        var list = (await client.GetFromJsonAsync<DependencyList>($"/api/analyses/{analysisId}/dependencies", Ct))!;

        Assert.False(list.HasGraph);
        Assert.Empty(Assert.Single(list.Items).DependsOn);
    }

    private static UploadedFinding ScaFinding(string advisory, Severity severity, string lockfile, string package, params string[] versions) => new(
        advisory,
        FindingKind.Sca,
        severity,
        ScaFindingMessage.Format(package, versions, $"{advisory}. No fixed version is available."),
        lockfile,
        Line: null,
        Fingerprint.Compute(advisory, lockfile, package, null).Value,
        HelpUri: null);

    private async Task<ProjectDetail> GetProjectAsync(Guid id)
    {
        using var client = await ReaderAsync();
        return (await client.GetFromJsonAsync<ProjectDetail>($"/api/projects/{id}", Ct))!;
    }

    private Task<HttpClient> ReaderAsync() => server.ReaderAsync();

    private async Task<Guid> AnalysisWithFindingsAsync()
    {
        var (_, token) = await server.CreateProjectAsync();
        UploadedFinding[] old = [Finding("OLD-LOW", Severity.Low), Finding("OLD-CRIT", Severity.Critical), Finding("OLD-HIGH", Severity.High)];
        await UploadAsync(token, "main", "a1a1a1a", old);
        return (await UploadAsync(token, "main", "b2b2b2b", [.. old, Finding("NEW-MED", Severity.Medium)])).AnalysisId;
    }

    private async Task<FindingsPage> GetFindingsAsync(Guid analysisId, string query)
    {
        using var client = await ReaderAsync();
        return (await client.GetFromJsonAsync<FindingsPage>($"/api/analyses/{analysisId}/findings{query}", Ct))!;
    }

    private Task<AnalysisUploadResponse> UploadAsync(string token, string branch, string commit, params UploadedFinding[] findings) =>
        server.UploadAsync(token, branch, commit, findings);

    private static UploadedFinding Finding(string ruleId, Severity severity, FindingKind kind = FindingKind.Sca) => DashboardData.Finding(ruleId, severity, kind);
}
