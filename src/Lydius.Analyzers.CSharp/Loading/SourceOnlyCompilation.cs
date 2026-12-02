using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lydius.Analyzers.CSharp.Loading;

/// <summary>
/// Compiles loose C# files against the running .NET framework's assemblies, plus the implicit usings
/// of an SDK project. Used when MSBuild cannot load the code, and by tests.
/// </summary>
internal static class SourceOnlyCompilation
{
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    private static readonly Lazy<List<MetadataReference>> FrameworkReferences = new(LoadFrameworkReferences);

    /// <param name="sources">(path, text) pairs; the path is kept as the tree's file path.</param>
    public static AnalysisUnit Create(IEnumerable<(string Path, string Text)> sources, CancellationToken ct = default)
    {
        var trees = sources.Select(s => CSharpSyntaxTree.ParseText(s.Text, ParseOptions, s.Path, cancellationToken: ct)).ToList();
        var usings = CSharpSyntaxTree.ParseText(ImplicitUsings, ParseOptions, "<implicit usings>", cancellationToken: ct);
        var compilation = CSharpCompilation.Create(
            "Lydius.SourceOnly",
            [.. trees, usings],
            FrameworkReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return new AnalysisUnit(compilation, trees);
    }

    private static List<MetadataReference> LoadFrameworkReferences()
    {
        var directory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = new List<MetadataReference>();
        foreach (var path in Directory.EnumerateFiles(directory, "*.dll"))
        {
            try
            {
                using var stream = File.OpenRead(path);
                using var reader = new System.Reflection.PortableExecutable.PEReader(stream);
                if (reader.HasMetadata)
                {
                    references.Add(MetadataReference.CreateFromFile(path));
                }
            }
            catch (BadImageFormatException)
            {
                // Native library: not a reference.
            }
        }

        return references;
    }
}
