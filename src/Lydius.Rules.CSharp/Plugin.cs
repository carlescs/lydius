using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.csharp",
    "C# rules",
    "Roslyn-based security and quality checks for C#: injection, missing authorization, open redirects, SSRF, weak cryptography, unsafe deserialization, insecure cookies and configuration, swallowed errors, async and disposal mistakes, and complexity.")]
