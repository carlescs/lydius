namespace Lydius.Coverage.Parsers;

/// <summary>
/// Reads LCOV tracefiles: <c>SF:&lt;path&gt;</c> starts a file, <c>DA:&lt;line&gt;,&lt;hits&gt;[,&lt;checksum&gt;]</c> gives a line's
/// hits, <c>BRDA:&lt;line&gt;,&lt;block&gt;,&lt;branch&gt;,&lt;taken|-&gt;</c> one branch, <c>end_of_record</c> ends the file.
/// A file listed twice (one record per test) is merged.
/// </summary>
internal static class LcovParser
{
    public static ParsedReport Parse(TextReader text)
    {
        var files = new Dictionary<string, FileCoverage>(StringComparer.Ordinal);
        FileCoverage? current = null;
        var branches = new Dictionary<int, (long Total, long Covered)>();
        var sawRecord = false;

        while (text.ReadLine() is { } raw)
        {
            var line = raw.Trim();
            if (line.StartsWith("SF:", StringComparison.Ordinal))
            {
                Flush(current, branches);
                var path = line[3..].Trim();
                current = path.Length == 0 ? null : new FileCoverage(path);
                sawRecord = true;
            }
            else if (current is null)
            {
                continue;
            }
            else if (line.StartsWith("DA:", StringComparison.Ordinal))
            {
                var parts = line[3..].Split(',');
                if (parts.Length >= 2 && CoverageXml.Number(parts[0]) is { } number and >= 1 and <= FileCoverage.MaxLine)
                {
                    current.Add((int)number, LineCoverage.Of(CoverageXml.Number(parts[1]) ?? 0, 0, 0));
                }
            }
            else if (line.StartsWith("BRDA:", StringComparison.Ordinal))
            {
                var parts = line[5..].Split(',');
                if (parts.Length >= 4 && CoverageXml.Number(parts[0]) is { } number and >= 1 and <= FileCoverage.MaxLine)
                {
                    var taken = parts[3] != "-" && (CoverageXml.Number(parts[3]) ?? 0) > 0 ? 1 : 0;
                    var (total, covered) = branches.GetValueOrDefault((int)number);
                    branches[(int)number] = (total + 1, covered + taken);
                }
            }
            else if (line == "end_of_record")
            {
                Flush(current, branches);
                files[current.Path] = files.TryGetValue(current.Path, out var existing) ? Merged(existing, current) : current;
                current = null;
            }
        }

        if (current is not null)
        {
            // A last record without end_of_record still counts.
            Flush(current, branches);
            files[current.Path] = files.TryGetValue(current.Path, out var existing) ? Merged(existing, current) : current;
        }

        if (!sawRecord)
        {
            throw new CoverageFormatException("not an LCOV tracefile (no SF: records).");
        }

        return new ParsedReport(CoverageFormat.Lcov, [], [.. files.Values]);
    }

    private static FileCoverage Merged(FileCoverage existing, FileCoverage added)
    {
        existing.Add(added);
        return existing;
    }

    /// <summary>Adds the record's branches to its lines; a branch on a line without <c>DA</c> still makes it coverable.</summary>
    private static void Flush(FileCoverage? file, Dictionary<int, (long Total, long Covered)> branches)
    {
        if (file is not null)
        {
            foreach (var (line, (total, covered)) in branches)
            {
                var hits = file.Lines.TryGetValue(line, out var existing) ? existing.Hits : covered > 0 ? 1 : 0;
                file.Lines[line] = LineCoverage.Of(hits, total, covered);
            }
        }

        branches.Clear();
    }
}
