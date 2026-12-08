using Lydius.Testing;

namespace Lydius.Analyzers.Secrets.Tests;

public sealed class SecretRedactorTests
{
    [Fact]
    public void Masks_every_secret_and_keeps_the_lines()
    {
        var source = TestPaths.Fixture("secrets", "app");
        var text = string.Join(
            "\n",
            Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                .Select(f => FakeSecrets.Fill(File.ReadAllText(f))));

        var redacted = SecretRedactor.Redact(text, TestRules.All);

        Assert.NotNull(redacted);
        foreach (var part in FakeSecrets.All.Values.SelectMany(v => v.Split('\n')).Where(v => v.Length >= 8 && !v.StartsWith("-----", StringComparison.Ordinal)))
        {
            // Every value and every line of the private key; its BEGIN and END markers stay.
            Assert.DoesNotContain(part, redacted, StringComparison.Ordinal);
        }

        Assert.Equal(text.Split('\n').Length, redacted.Split('\n').Length);
        Assert.Equal(text.Length, redacted.Length);
    }

    [Fact]
    public void Masks_weak_values_that_are_not_reported()
    {
        // The generic rule reports no value without a digit, but the redactor masks it all the same.
        var redacted = SecretRedactor.Redact("db_password = \"letmein-please\"\nother = 1", TestRules.All);

        Assert.Equal("db_password = \"**************\"\nother = 1", redacted);
    }

    [Fact]
    public void Leaves_text_without_secrets_alone()
    {
        const string Code = "var total = items.Sum(i => i.Price);\n";

        Assert.Same(Code, SecretRedactor.Redact(Code, TestRules.All));
    }
}
