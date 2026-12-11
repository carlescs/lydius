using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lydius.Analyzers.ESLint;

/// <summary>
/// An ESLint report as its <c>json</c> formatter writes it (an array of file results), or its <c>json-with-metadata</c>
/// formatter (<c>{ results, metadata: { rulesMeta } }</c>), which adds each rule's documentation link.
/// </summary>
internal sealed record ESLintReport(IReadOnlyList<ESLintFileResult> Results, IReadOnlyDictionary<string, ESLintRuleMeta> RulesMeta)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Reads a report; throws <see cref="ESLintReportException"/> when the content is not one.</summary>
    public static async Task<ESLintReport> ReadAsync(Stream stream, CancellationToken ct)
    {
        JsonDocument document;
        try
        {
            document = await JsonDocument.ParseAsync(stream, new JsonDocumentOptions { MaxDepth = 64 }, ct);
        }
        catch (JsonException ex)
        {
            throw new ESLintReportException($"not valid JSON ({ex.Message})", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            try
            {
                return root.ValueKind switch
                {
                    JsonValueKind.Array => new(ReadResults(root), new Dictionary<string, ESLintRuleMeta>()),
                    JsonValueKind.Object when root.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array =>
                        new(ReadResults(results), ReadRulesMeta(root)),
                    _ => throw NotAReport(),
                };
            }
            catch (JsonException ex)
            {
                throw new ESLintReportException($"not an ESLint report ({ex.Message})", ex);
            }
        }
    }

    private static List<ESLintFileResult> ReadResults(JsonElement array)
    {
        var results = array.Deserialize<List<ESLintFileResult?>>(Json) ?? [];
        if (results.Any(r => r is null || string.IsNullOrWhiteSpace(r.FilePath) || r.Messages is null))
        {
            throw NotAReport();
        }

        return results!;
    }

    private static Dictionary<string, ESLintRuleMeta> ReadRulesMeta(JsonElement root) =>
        root.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object
            && metadata.TryGetProperty("rulesMeta", out var rulesMeta) && rulesMeta.ValueKind == JsonValueKind.Object
            ? rulesMeta.EnumerateObject()
                .Where(p => p.Value.ValueKind == JsonValueKind.Object)
                .ToDictionary(p => p.Name, p => DocsOf(p.Value), StringComparer.Ordinal)
            : new Dictionary<string, ESLintRuleMeta>(StringComparer.Ordinal);

    private static ESLintRuleMeta DocsOf(JsonElement meta) =>
        new(meta.TryGetProperty("docs", out var docs) && docs.ValueKind == JsonValueKind.Object
            && docs.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String
            ? url.GetString()
            : null);

    private static ESLintReportException NotAReport() =>
        new("not an ESLint report: write it with `eslint --format json` (or json-with-metadata).");
}

/// <summary>The messages ESLint reported for one file.</summary>
/// <param name="FilePath">The file, absolute, as ESLint saw it.</param>
internal sealed record ESLintFileResult(string FilePath, IReadOnlyList<ESLintMessage> Messages);

/// <param name="RuleId">The rule; null for a parse error.</param>
/// <param name="Severity">1 for a warning, 2 for an error.</param>
/// <param name="Line">1-based line.</param>
/// <param name="Column">1-based column, in UTF-16 code units.</param>
/// <param name="Fatal">True for a parse error: ESLint could not lint the file.</param>
internal sealed record ESLintMessage(
    string? RuleId,
    int Severity,
    string? Message,
    int? Line,
    int? Column,
    int? EndLine,
    int? EndColumn,
    [property: JsonPropertyName("fatal")] bool Fatal = false);

/// <summary>What <c>json-with-metadata</c> says about a rule.</summary>
internal sealed record ESLintRuleMeta(string? DocsUrl);

/// <summary>The file is not an ESLint report.</summary>
public sealed class ESLintReportException : Exception
{
    public ESLintReportException()
    {
    }

    public ESLintReportException(string message)
        : base(message)
    {
    }

    public ESLintReportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
