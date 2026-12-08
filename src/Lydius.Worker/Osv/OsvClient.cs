using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;

namespace Lydius.Worker.Osv;

/// <summary>Reads OSV's per-ecosystem data exports (https://google.github.io/osv.dev/data/).</summary>
internal sealed partial class OsvClient(HttpClient http, ILogger<OsvClient> logger)
{
    /// <summary>Every advisory of an ecosystem, from <c>{ecosystem}/all.zip</c>.</summary>
    public async IAsyncEnumerable<OsvAdvisory> GetAllAsync(Ecosystem ecosystem, [EnumeratorCancellation] CancellationToken ct)
    {
        // ZipArchive needs a seekable stream, and the npm archive is a few hundred MB: spool to disk, in a directory only
        // this process can read (CreateTempSubdirectory makes it private on Unix). The file goes away when it is closed.
        var directory = Directory.CreateTempSubdirectory("lydius-osv-");
        try
        {
            await using var spool = new FileStream(
                Path.Combine(directory.FullName, "all.zip"),
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose);
            using (var response = await http.GetAsync(Url(ecosystem, "all.zip"), HttpCompletionOption.ResponseHeadersRead, ct))
            {
                response.EnsureSuccessStatusCode();
                await response.Content.CopyToAsync(spool, ct);
            }

            spool.Position = 0;
            await using var zip = await ZipArchive.CreateAsync(spool, ZipArchiveMode.Read, leaveOpen: true, entryNameEncoding: null, ct);
            foreach (var entry in zip.Entries)
            {
                if (!entry.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                await using var stream = await entry.OpenAsync(ct);
                OsvAdvisory advisory;
                try
                {
                    advisory = await OsvJson.DeserializeAsync(stream, ct);
                }
                catch (System.Text.Json.JsonException ex)
                {
                    LogInvalidEntry(logger, ex, entry.FullName);
                    continue;
                }

                yield return advisory;
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Ids of advisories modified after <paramref name="since"/>, newest first, from <c>{ecosystem}/modified_id.csv</c>
    /// (lines of <c>modified,id</c>, sorted newest first, so reading stops at the first older line).
    /// </summary>
    public async IAsyncEnumerable<(DateTimeOffset Modified, string Id)> GetModifiedSinceAsync(
        Ecosystem ecosystem, DateTimeOffset since, [EnumeratorCancellation] CancellationToken ct)
    {
        using var response = await http.GetAsync(Url(ecosystem, "modified_id.csv"), HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            var comma = line.IndexOf(',', StringComparison.Ordinal);
            if (comma <= 0
                || !DateTimeOffset.TryParse(line[..comma], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var modified))
            {
                continue;
            }

            // OSV writes nanoseconds; PostgreSQL keeps microseconds. Compare at the stored precision,
            // or the newest advisory would look changed on every run.
            modified = TruncateToMicroseconds(modified);
            if (modified <= TruncateToMicroseconds(since))
            {
                yield break;
            }

            yield return (modified, line[(comma + 1)..].Trim());
        }
    }

    /// <summary>One advisory, or null if OSV no longer has it or it can't be read (logged and skipped, like in <see cref="GetAllAsync"/>).</summary>
    public async Task<OsvAdvisory?> GetAsync(Ecosystem ecosystem, string id, CancellationToken ct)
    {
        using var response = await http.GetAsync(Url(ecosystem, $"{Uri.EscapeDataString(id)}.json"), ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        try
        {
            return await OsvJson.DeserializeAsync(stream, ct);
        }
        catch (System.Text.Json.JsonException ex)
        {
            // One bad document must not fail the whole incremental sync (and block its progress forever).
            LogInvalidEntry(logger, ex, id);
            return null;
        }
    }

    private static DateTimeOffset TruncateToMicroseconds(DateTimeOffset value) =>
        value.AddTicks(-(value.Ticks % 10));

    private static Uri Url(Ecosystem ecosystem, string file) =>
        new($"{Uri.EscapeDataString(ecosystem.ToOsvName())}/{file}", UriKind.Relative);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipping unreadable OSV entry {Entry}")]
    private static partial void LogInvalidEntry(ILogger logger, Exception exception, string entry);
}
