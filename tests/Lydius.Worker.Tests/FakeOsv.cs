using System.IO.Compression;
using System.Text.Json.Nodes;
using Lydius.Testing;
using Lydius.Worker.Osv;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lydius.Worker.Tests;

/// <summary>An in-memory stand-in for OSV's data bucket, seeded from tests/fixtures/osv.</summary>
internal sealed class FakeOsv
{
    public FakeHttpHandler Handler { get; } = new();

    public static string Fixture(string id) => File.ReadAllText(TestPaths.Fixture("osv", id + ".json"));

    /// <summary>Returns the fixture with "modified" (and optionally "withdrawn") replaced.</summary>
    public static string Modified(string id, DateTimeOffset modified, DateTimeOffset? withdrawn = null)
    {
        var json = JsonNode.Parse(Fixture(id))!;
        json["modified"] = modified.ToString("O");
        if (withdrawn is not null)
        {
            json["withdrawn"] = withdrawn.Value.ToString("O");
        }

        return json.ToJsonString();
    }

    /// <summary>
    /// Returns the fixture with an extra "affected" entry that has no "package", only a GIT range, as OSV allows
    /// (https://ossf.github.io/osv-schema/#affectedpackage-field).
    /// </summary>
    public static string WithPackagelessAffected(string id, DateTimeOffset? modified = null)
    {
        var json = JsonNode.Parse(Fixture(id))!;
        if (modified is not null)
        {
            json["modified"] = modified.Value.ToString("O");
        }

        json["affected"]!.AsArray().Add(JsonNode.Parse(
            """{ "ranges": [{ "type": "GIT", "repo": "https://github.com/example/repo", "events": [{ "introduced": "0" }, { "fixed": "abc123" }] }] }"""));
        return json.ToJsonString();
    }

    public FakeOsv WithArchive(string ecosystem, params (string Id, string Json)[] advisories)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (id, json) in advisories)
            {
                using var writer = new StreamWriter(zip.CreateEntry(id + ".json").Open());
                writer.Write(json);
            }

            using var notes = new StreamWriter(zip.CreateEntry("README.txt").Open());
            notes.Write("not an advisory");
        }

        Handler.MapBytes($"/{ecosystem}/all.zip", buffer.ToArray());
        return this;
    }

    public FakeOsv WithAdvisory(string ecosystem, string id, string json)
    {
        Handler.MapText($"/{ecosystem}/{id}.json", json);
        return this;
    }

    /// <summary>modified_id.csv, newest first as OSV publishes it.</summary>
    public FakeOsv WithModifiedIndex(string ecosystem, params (DateTimeOffset Modified, string Id)[] entries)
    {
        Handler.MapText(
            $"/{ecosystem}/modified_id.csv",
            string.Join('\n', entries.OrderByDescending(e => e.Modified).Select(e => $"{e.Modified:O},{e.Id}")));
        return this;
    }

    public OsvClient CreateClient() =>
        new(new HttpClient(Handler) { BaseAddress = new Uri("https://osv.test/") }, NullLogger<OsvClient>.Instance);
}
