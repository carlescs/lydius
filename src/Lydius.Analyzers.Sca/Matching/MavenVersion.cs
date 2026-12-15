using System.Numerics;

namespace Lydius.Analyzers.Sca.Matching;

/// <summary>
/// A Maven version, ordered as Maven's <c>ComparableVersion</c> orders it (the order OSV's Maven ranges use): numbers
/// and words split on <c>.</c>, <c>-</c> and digit/letter changes; numbers compare as numbers; qualifiers order
/// <c>alpha</c> &lt; <c>beta</c> &lt; <c>milestone</c> &lt; <c>rc</c> (<c>cr</c>) &lt; <c>snapshot</c> &lt; release
/// (<c>ga</c>, <c>final</c>, <c>release</c> or nothing) &lt; <c>sp</c> &lt; any other word, which compare as text;
/// <c>a1</c>, <c>b1</c>, <c>m1</c> are short for <c>alpha-1</c>, <c>beta-1</c>, <c>milestone-1</c>. So
/// <c>1.0-alpha-1 &lt; 1.0-rc1 &lt; 1.0 = 1.0.0 = 1.0.RELEASE &lt; 1.0-sp1 &lt; 1.0-jre &lt; 1.0.1</c>.
/// </summary>
internal sealed class MavenVersion : IComparable<MavenVersion>
{
    private static readonly string[] Qualifiers = ["alpha", "beta", "milestone", "rc", "snapshot", "", "sp"];

    private static readonly string ReleaseIndex = Array.IndexOf(Qualifiers, string.Empty).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private readonly ListItem items;

    private MavenVersion(string text, ListItem items)
    {
        Text = text;
        this.items = items;
        Canonical = items.ToString();
    }

    public string Text { get; }

    /// <summary>The version with its parts normalized: equal versions have equal canonical forms.</summary>
    public string Canonical { get; }

    public static bool TryParse(string? value, out MavenVersion version)
    {
        version = null!;
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Any(char.IsWhiteSpace) || value.Contains('$', StringComparison.Ordinal)
            || value.IndexOfAny(['[', ']', '(', ')', ',']) >= 0)
        {
            return false;
        }

        var text = value.Trim();
        version = new MavenVersion(text, Parse(text.ToLowerInvariant()));
        return true;
    }

    public int CompareTo(MavenVersion? other) => other is null ? 1 : items.CompareTo(other.items);

    public override string ToString() => Text;

    private static ListItem Parse(string version)
    {
        var root = new ListItem();
        var list = root;
        var stack = new Stack<ListItem>();
        stack.Push(list);
        var isDigit = false;
        var start = 0;

        void Sublist()
        {
            var sub = new ListItem();
            list.Add(sub);
            list = sub;
            stack.Push(list);
        }

        for (var i = 0; i < version.Length; i++)
        {
            var c = version[i];
            if (c == '.')
            {
                list.Add(i == start ? IntItem.Zero : ParseItem(isDigit, version[start..i]));
                start = i + 1;
            }
            else if (c == '-')
            {
                list.Add(i == start ? IntItem.Zero : ParseItem(isDigit, version[start..i]));
                start = i + 1;
                Sublist();
            }
            else if (char.IsAsciiDigit(c))
            {
                if (!isDigit && i > start)
                {
                    list.Add(new StringItem(version[start..i], followedByDigit: true));
                    start = i;
                    Sublist();
                }

                isDigit = true;
            }
            else
            {
                if (isDigit && i > start)
                {
                    list.Add(ParseItem(true, version[start..i]));
                    start = i;
                    Sublist();
                }

                isDigit = false;
            }
        }

        if (version.Length > start)
        {
            list.Add(ParseItem(isDigit, version[start..]));
        }

        while (stack.Count > 0)
        {
            stack.Pop().Normalize();
        }

        return root;
    }

    private static Item ParseItem(bool isDigit, string text) =>
        isDigit ? new IntItem(BigInteger.Parse(text, System.Globalization.CultureInfo.InvariantCulture)) : new StringItem(text, followedByDigit: false);

    private abstract class Item
    {
        public abstract bool IsNull { get; }

        /// <summary>Compared with <paramref name="other"/>; a null item stands for a part the other version lacks.</summary>
        public abstract int CompareTo(Item? other);
    }

    private sealed class IntItem(BigInteger value) : Item
    {
        public static readonly IntItem Zero = new(BigInteger.Zero);

        public override bool IsNull => value.IsZero;

        public override int CompareTo(Item? other) => other switch
        {
            null => value.IsZero ? 0 : 1,
            IntItem i => value.CompareTo(i.Value),
            _ => 1, // a number is newer than a word or a sublist
        };

        private BigInteger Value => value;

        public override string ToString() => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class StringItem : Item
    {
        private readonly string value;

        public StringItem(string value, bool followedByDigit)
        {
            if (followedByDigit && value.Length == 1)
            {
                value = value[0] switch
                {
                    'a' => "alpha",
                    'b' => "beta",
                    'm' => "milestone",
                    _ => value,
                };
            }

            this.value = value switch
            {
                "ga" or "final" or "release" => string.Empty,
                "cr" => "rc",
                _ => value,
            };
        }

        public override bool IsNull => Comparable(value) == ReleaseIndex;

        public override int CompareTo(Item? other) => other switch
        {
            null => string.CompareOrdinal(Comparable(value), ReleaseIndex),
            StringItem s => string.CompareOrdinal(Comparable(value), Comparable(s.value)),
            _ => -1, // a word is older than a number or a sublist
        };

        public override string ToString() => value;

        /// <summary>Known qualifiers by their rank; other words after all of them, as text.</summary>
        private static string Comparable(string qualifier)
        {
            var index = Array.IndexOf(Qualifiers, qualifier);
            return index == -1 ? $"{Qualifiers.Length}-{qualifier}" : index.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    private sealed class ListItem : Item
    {
        private readonly List<Item> items = [];

        public override bool IsNull => items.Count == 0;

        public void Add(Item item) => items.Add(item);

        /// <summary>Drops trailing zeros and release qualifiers: 1.0.0 is 1, 1.0-final is 1.</summary>
        public void Normalize()
        {
            for (var i = items.Count - 1; i >= 0; i--)
            {
                if (items[i].IsNull)
                {
                    items.RemoveAt(i);
                }
                else if (items[i] is not ListItem)
                {
                    break;
                }
            }
        }

        public override int CompareTo(Item? other)
        {
            switch (other)
            {
                case null:
                    return items.Count == 0 ? 0 : items[0].CompareTo(null);
                case IntItem:
                    return -1;
                case StringItem:
                    return 1;
            }

            var right = ((ListItem)other).items;
            for (var i = 0; i < Math.Max(items.Count, right.Count); i++)
            {
                var l = i < items.Count ? items[i] : null;
                var r = i < right.Count ? right[i] : null;
                var result = l is null ? (r is null ? 0 : -r.CompareTo(null)) : l.CompareTo(r);
                if (result != 0)
                {
                    return result;
                }
            }

            return 0;
        }

        public override string ToString() => string.Join(".", items.Select(i => i is ListItem ? $"-{i}" : i.ToString()));
    }
}
