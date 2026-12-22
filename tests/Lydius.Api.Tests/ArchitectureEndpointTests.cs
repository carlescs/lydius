using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Dashboard;
using Lydius.Core.Contracts;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>The architecture metrics and dependency graph endpoints (ADR 0068).</summary>
public sealed class ArchitectureEndpointTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static readonly string[] Exclusions = ["generated/**"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_architecture_metrics_with_filtering_sorting_and_paging()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var excludeResponse = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{projectId}",
            new { analysisExclusions = Exclusions },
            Ct);
        excludeResponse.EnsureSuccessStatusCode();

        var metrics = new UploadedArchitectureMetrics(
            [
                new UploadedModuleMetrics("App.Billing", "csharp", 2, 1, 3, 2, 0.4, 0.5, 0.1),
                new UploadedModuleMetrics("app/ui", "typescript", 1, 0, 0, 4, 1.0, 0.0, 0.0),
            ],
            [
                new UploadedTypeMetrics("InvoiceService", "App.Billing", "src/Billing/InvoiceService.cs", 10, "csharp", "class", 5, 2, 1, 6, 0.857, 2),
                new UploadedTypeMetrics("IBilling", "App.Billing", "src/Billing/IBilling.cs", 4, "csharp", "interface", 1, 0, 4, 1, 0.2, 0),
                new UploadedTypeMetrics("BillingCard", "app/ui", "web/BillingCard.ts", 8, "typescript", "class", 3, 1, 0, 3, 1.0, 1),
                new UploadedTypeMetrics("GeneratedStub", "App.Billing", "generated/Stub.cs", 1, "csharp", "class", 1, 0, 0, 10, 1.0, 1),
            ],
            [
                new UploadedArchitectureEdge("app/ui", "App.Billing", "typescript", 2),
            ],
            [
                new UploadedArchitectureEdge("App.Billing::InvoiceService", "App.Billing::IBilling", "csharp", 1),
                new UploadedArchitectureEdge("App.Billing::GeneratedStub", "App.Billing::IBilling", "csharp", 1),
            ]);

        using var uploader = server.CreateClient(token);
        var upload = await uploader.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(
            "main",
            "0123456789abcdef0123456789abcdef01234567",
            [],
            [],
            ArchitectureMetrics: metrics), Ct);
        upload.EnsureSuccessStatusCode();
        var result = (await upload.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;

        var missing = await admin.GetAsync(new Uri($"/api/analyses/{Guid.NewGuid()}/architecture", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var defaultPage = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?page=1&pageSize=2", Ct))!;
        Assert.NotNull(defaultPage.Summary);
        Assert.Equal(2, defaultPage.Summary.ModuleCount);
        Assert.Equal(3, defaultPage.Summary.TypeCount);
        Assert.Equal(3, defaultPage.TotalTypes);
        Assert.Equal(["InvoiceService", "BillingCard"], defaultPage.Types.Select(t => t.Name));
        Assert.Equal(["App.Billing", "app/ui"], defaultPage.Modules.Select(m => m.Name));

        var filtered = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?language=csharp&q=Billing", Ct))!;
        Assert.Single(filtered.Modules);
        // The tiles follow the language, not the search.
        Assert.Equal((1, 2), (filtered.Summary!.ModuleCount, filtered.Summary.TypeCount));
        Assert.Equal(["InvoiceService", "IBilling"], filtered.Types.Select(t => t.Name));

        var byAfferent = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?sort=Afferent", Ct))!;
        Assert.Equal(["IBilling", "InvoiceService", "BillingCard"], byAfferent.Types.Select(t => t.Name));

        var byInstability = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?sort=Instability", Ct))!;
        Assert.Equal(["BillingCard", "InvoiceService", "IBilling"], byInstability.Types.Select(t => t.Name));

        var byCohesion = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?sort=Cohesion", Ct))!;
        Assert.Equal(["InvoiceService", "BillingCard", "IBilling"], byCohesion.Types.Select(t => t.Name));

        var byName = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?sort=Name", Ct))!;
        Assert.Equal(["BillingCard", "IBilling", "InvoiceService"], byName.Types.Select(t => t.Name));
    }

    [Fact]
    public async Task Returns_architecture_graph_and_handles_missing_metrics()
    {
        var (_, token) = await server.CreateProjectAsync();
        using var uploader = server.CreateClient(token);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var emptyUpload = await uploader.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(
            "main",
            "1111111111111111111111111111111111111111",
            [],
            []), Ct);
        emptyUpload.EnsureSuccessStatusCode();
        var emptyResult = (await emptyUpload.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;

        var emptyMetrics = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{emptyResult.AnalysisId}/architecture", Ct))!;
        Assert.Null(emptyMetrics.Summary);
        Assert.Empty(emptyMetrics.Modules);
        Assert.Empty(emptyMetrics.Types);

        var emptyGraph = (await admin.GetFromJsonAsync<ArchitectureGraphResponse>(
            $"/api/analyses/{emptyResult.AnalysisId}/architecture/graph", Ct))!;
        Assert.Null(emptyGraph.Summary);
        Assert.Empty(emptyGraph.ModuleEdges);
        Assert.Empty(emptyGraph.TypeEdges);

        var missingGraph = await admin.GetAsync(new Uri($"/api/analyses/{Guid.NewGuid()}/architecture/graph", UriKind.Relative), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missingGraph.StatusCode);

        var upload = await uploader.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(
            "main",
            "2222222222222222222222222222222222222222",
            [],
            [],
            ArchitectureMetrics: new UploadedArchitectureMetrics(
                [
                    new UploadedModuleMetrics("App.Core", "csharp", 1, 0, 1, 0, 0.0, 0.0, 1.0),
                    new UploadedModuleMetrics("app/web", "typescript", 1, 0, 0, 1, 1.0, 0.0, 0.0),
                ],
                [
                    new UploadedTypeMetrics("Engine", "App.Core", "src/Engine.cs", 5, "csharp", "class", 2, 1, 0, 1, 1.0, 1),
                    new UploadedTypeMetrics("View", "app/web", "web/view.ts", 3, "typescript", "class", 1, 0, 0, 1, 1.0, 1),
                ],
                [
                    new UploadedArchitectureEdge("app/web", "App.Core", "typescript", 1),
                ],
                [
                    new UploadedArchitectureEdge("App.Core::Engine", "App.Core::Helper", "csharp", 2),
                ])), Ct);
        upload.EnsureSuccessStatusCode();
        var result = (await upload.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;

        var fullGraph = (await admin.GetFromJsonAsync<ArchitectureGraphResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture/graph", Ct))!;
        Assert.Equal(2, fullGraph.Modules.Count);
        Assert.Single(fullGraph.ModuleEdges);
        Assert.Single(fullGraph.TypeEdges);

        var csGraph = (await admin.GetFromJsonAsync<ArchitectureGraphResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture/graph?language=csharp", Ct))!;
        Assert.Single(csGraph.Modules);
        Assert.Single(csGraph.Types);
        Assert.Empty(csGraph.ModuleEdges);
        Assert.Single(csGraph.TypeEdges);
    }

    [Fact]
    public async Task Reports_dependency_cycles_and_the_projects_limits()
    {
        var (projectId, token) = await server.CreateProjectAsync();
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);
        var settings = await admin.PatchAsJsonAsync(
            $"/api/admin/projects/{projectId}",
            new { ruleSettings = new Dictionary<string, Dictionary<string, object>> { ["csharp/high-coupling"] = new() { ["max"] = 12 } } },
            Ct);
        settings.EnsureSuccessStatusCode();

        using var uploader = server.CreateClient(token);
        var upload = await uploader.PostAsJsonAsync("/api/analyses", new AnalysisUploadRequest(
            "main",
            "3333333333333333333333333333333333333333",
            [],
            [],
            ArchitectureMetrics: new UploadedArchitectureMetrics(
                [
                    new UploadedModuleMetrics("App.Api", "csharp", 1, 0, 1, 1, 0.5, 0.0, 0.5),
                    new UploadedModuleMetrics("App.Core", "csharp", 1, 0, 1, 1, 0.5, 0.0, 0.5),
                    new UploadedModuleMetrics("App.Data", "csharp", 1, 0, 0, 1, 1.0, 0.0, 0.0),
                ],
                [
                    new UploadedTypeMetrics("Controller", "App.Api", "src/Api/Controller.cs", 1, "csharp", "class", 1, 1, 1, 1, 0.5, 1),
                    new UploadedTypeMetrics("Service", "App.Core", "src/Core/Service.cs", 1, "csharp", "class", 1, 1, 1, 1, 0.5, 1),
                ],
                [
                    new UploadedArchitectureEdge("App.Api", "App.Core", "csharp", 1),
                    new UploadedArchitectureEdge("App.Core", "App.Api", "csharp", 1),
                    new UploadedArchitectureEdge("App.Data", "App.Core", "csharp", 1),
                ],
                [
                    new UploadedArchitectureEdge("App.Api::Controller", "App.Core::Service", "csharp", 1),
                ])), Ct);
        upload.EnsureSuccessStatusCode();
        var result = (await upload.Content.ReadFromJsonAsync<AnalysisUploadResponse>(Ct))!;

        var graph = (await admin.GetFromJsonAsync<ArchitectureGraphResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture/graph", Ct))!;
        var cycle = Assert.Single(graph.ModuleCycles);
        Assert.Equal(["App.Api", "App.Core"], cycle.Members);
        Assert.Empty(graph.TypeCycles);
        Assert.Contains(new ArchitectureLimits("csharp", 12, 1), graph.Limits);
        Assert.Contains(new ArchitectureLimits("typescript", 25, 1), graph.Limits);

        // Cycles do not depend on the search, only on the language.
        var metrics = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?q=Data", Ct))!;
        Assert.Single(metrics.ModuleCycles);
        Assert.Contains(new ArchitectureLimits("csharp", 12, 1), metrics.Limits);

        var typescript = (await admin.GetFromJsonAsync<ArchitectureMetricsResponse>(
            $"/api/analyses/{result.AnalysisId}/architecture?language=typescript", Ct))!;
        Assert.Empty(typescript.ModuleCycles);
    }
}
