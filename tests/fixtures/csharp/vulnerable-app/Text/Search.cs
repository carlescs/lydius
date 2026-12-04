using System.Text.RegularExpressions;

namespace VulnerableApp.Text;

public sealed record Customer(string Name, string Email);

public static class Search
{
    public static bool Matches(string text, string term) => Regex.IsMatch(text, "\\b" + term + "\\b");

    public static bool IsValidName(string name) => Regex.IsMatch(name, @"^([a-zA-Z]+\s?)*$");

    public static string EmailOf(IEnumerable<Customer> customers, string name)
    {
        var customer = customers.FirstOrDefault(c => c.Name == name);
        return customer.Email;
    }

    // Safe: escaped, a timeout, and a null check.
    public static bool MatchesSafely(string text, string term) =>
        Regex.IsMatch(text, "\\b" + Regex.Escape(term) + "\\b", RegexOptions.None, TimeSpan.FromSeconds(1));

    public static string? EmailOrNull(IEnumerable<Customer> customers, string name) =>
        customers.FirstOrDefault(c => c.Name == name)?.Email;
}
