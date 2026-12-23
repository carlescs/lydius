using Microsoft.CodeAnalysis;

namespace Lydius.Analyzers.CSharp.Loading;

/// <summary>Source files to analyze, with the compilation that gives them meaning.</summary>
/// <param name="IsComplete">
/// Whether the compilation has everything the build has (packages, project references, source generators), so what the
/// compiler says about it is what the build says.
/// </param>
internal sealed record AnalysisUnit(Compilation Compilation, IReadOnlyList<SyntaxTree> Trees, bool IsComplete = false);

/// <summary>How the C# code was loaded.</summary>
public enum LoadMode
{
    /// <summary>No C# files in the workspace.</summary>
    None,

    /// <summary>Solution or projects loaded with MSBuild: full type information (if restored).</summary>
    MSBuild,

    /// <summary>
    /// MSBuild could not load the code, so the files were compiled against the .NET framework only.
    /// Types from NuGet packages and other projects are matched by name.
    /// </summary>
    SourceOnly,
}

internal sealed record LoadResult(LoadMode Mode, IReadOnlyList<AnalysisUnit> Units, int ProjectCount, IReadOnlyList<string> Problems);
