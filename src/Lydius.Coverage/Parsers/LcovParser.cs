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
        var reader = new Reader();
        while (text.ReadLine() is { } raw)
        {
            reader.Read(raw.Trim());
        }

        // A last record without end_of_record still counts.
        reader.EndRecord();

        if (!reader.SawRecord)
        {
            throw new CoverageFormatException("not an LCOV tracefile (no SF: records).");
        }

        return new ParsedReport(CoverageFormat.Lcov, [], [.. reader.Files.Values]);
    }

    private sealed class Reader
    {
        private readonly Dictionary<int, (long Total, long Covered)> branches = [];
        private FileCoverage? current;

        public Dictionary<string, FileCoverage> Files { get; } = new(StringComparer.Ordinal);

        public bool SawRecord { get; private set; }

        public void Read(string line)
        {
            if (line.StartsWith("SF:", StringComparison.Ordinal))
            {
                StartRecord(line[3..].Trim());
            }
            else if (current is null)
            {
                return;
            }
            else if (line.StartsWith("DA:", StringComparison.Ordinal))
            {
                ReadLine(current, line[3..].Split(','));
            }
            else if (line.StartsWith("BRDA:", StringComparison.Ordinal))
            {
                ReadBranch(line[5..].Split(','));
            }
            else if (line == "end_of_record")
            {
                EndRecord();
            }
        }

        public void EndRecord()
        {
            if (current is null)
            {
                return;
            }

            AddBranches(current);
            if (Files.TryGetValue(current.Path, out var existing))
            {
                existing.Add(current);
            }
            else
            {
                Files[current.Path] = current;
            }

            current = null;
        }

        private void StartRecord(string path)
        {
            EndRecord();
            branches.Clear();
            current = path.Length == 0 ? null : new FileCoverage(path);
            SawRecord = true;
        }

        private static void ReadLine(FileCoverage file, string[] parts)
        {
            if (parts.Length >= 2 && LineNumber(parts[0]) is { } line)
            {
                file.Add(line, LineCoverage.Of(CoverageXml.Number(parts[1]) ?? 0, 0, 0));
            }
        }

        private void ReadBranch(string[] parts)
        {
            if (parts.Length < 4 || LineNumber(parts[0]) is not { } line)
            {
                return;
            }

            var taken = parts[3] != "-" && (CoverageXml.Number(parts[3]) ?? 0) > 0 ? 1 : 0;
            var (total, covered) = branches.GetValueOrDefault(line);
            branches[line] = (total + 1, covered + taken);
        }

        /// <summary>Adds the record's branches to its lines; a branch on a line without <c>DA</c> still makes it coverable.</summary>
        private void AddBranches(FileCoverage file)
        {
            foreach (var (line, (total, covered)) in branches)
            {
                var hits = file.Lines.TryGetValue(line, out var existing) ? existing.Hits : HitsOf(covered);
                file.Lines[line] = LineCoverage.Of(hits, total, covered);
            }

            branches.Clear();
        }

        private static int HitsOf(long coveredBranches) => coveredBranches > 0 ? 1 : 0;

        private static int? LineNumber(string value) =>
            CoverageXml.Number(value) is { } number and >= 1 and <= FileCoverage.MaxLine ? (int)number : null;
    }
}
