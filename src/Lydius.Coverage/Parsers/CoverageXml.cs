using System.Globalization;
using System.Xml;

namespace Lydius.Coverage.Parsers;

/// <summary>Shared XML reading for the coverage parsers: streaming, no DTDs or external entities, lenient numbers.</summary>
internal static class CoverageXml
{
    /// <summary>
    /// Cobertura reports often declare a DOCTYPE; it is ignored, never fetched or expanded, so reports cannot reach
    /// files or the network (XXE).
    /// </summary>
    public static XmlReader Open(Stream stream) => XmlReader.Create(stream, new XmlReaderSettings
    {
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = true,
        IgnoreProcessingInstructions = true,
        CloseInput = false,
    });

    /// <summary>A whole number attribute; decimals ("3.0") are truncated; null when missing or not a number.</summary>
    public static long? Number(XmlReader reader, string attribute) => Number(reader.GetAttribute(attribute));

    public static long? Number(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole))
        {
            return whole;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
            ? (long)Math.Clamp(number, long.MinValue, long.MaxValue)
            : null;
    }
}

/// <summary>A report that is not in the format it looked like, or one Lydius does not read.</summary>
public sealed class CoverageFormatException(string message) : Exception(message);
