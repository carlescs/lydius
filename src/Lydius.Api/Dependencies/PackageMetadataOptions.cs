namespace Lydius.Api.Dependencies;

public sealed class PackageMetadataOptions
{
    public const string SectionName = "PackageMetadata";

    /// <summary>When false, background registry lookups are skipped (e.g. air-gapped environments or unrelated tests).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Base URL of the npm registry (<c>/{package}/{version}</c>).</summary>
    public Uri NpmRegistryUrl { get; set; } = new("https://registry.npmjs.org/");

    /// <summary>Base URL of the NuGet flat container (<c>/{id}/{version}/{id}.nuspec</c>).</summary>
    public Uri NuGetFlatContainerUrl { get; set; } = new("https://api.nuget.org/v3-flatcontainer/");

    /// <summary>Base URL of a Maven repository (<c>/{group/path}/{artifact}/{version}/{artifact}-{version}.pom</c>).</summary>
    public Uri MavenRepositoryUrl { get; set; } = new("https://repo1.maven.org/maven2/");

    public int MaxParallelFetches { get; set; } = 8;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromHours(1);

    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
