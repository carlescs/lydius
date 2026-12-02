namespace Lydius.Analyzers.Secrets;

/// <summary>Shannon entropy, used to tell random-looking secrets from words and placeholders.</summary>
public static class Entropy
{
    /// <returns>Bits per character: 0 for "aaaa", about 4 for random alphanumerics, about 6 for random base64.</returns>
    public static double Shannon(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0)
        {
            return 0;
        }

        var counts = new Dictionary<char, int>();
        foreach (var c in value)
        {
            counts[c] = counts.GetValueOrDefault(c) + 1;
        }

        double entropy = 0;
        foreach (var count in counts.Values)
        {
            var p = (double)count / value.Length;
            entropy -= p * Math.Log2(p);
        }

        return entropy;
    }
}
