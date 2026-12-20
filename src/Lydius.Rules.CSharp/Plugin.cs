using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.csharp",
    "C# rules",
    "Roslyn-based security and quality checks for C#: injection, missing authorization, open redirects, SSRF, weak cryptography, unsafe deserialization, insecure cookies and configuration, weak TLS, keys and password hashing, swallowed errors, logic slips (identical operands and branches, broken loops, ignored results), lock, async and disposal mistakes, and complexity.")]
