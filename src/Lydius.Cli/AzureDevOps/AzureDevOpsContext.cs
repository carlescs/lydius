namespace Lydius.Cli.AzureDevOps;

/// <summary>An Azure Pipelines run on an Azure Repos Git repository, from its predefined variables.</summary>
/// <param name="CollectionUrl"><c>SYSTEM_COLLECTIONURI</c>, e.g. <c>https://dev.azure.com/org/</c>.</param>
/// <param name="Project"><c>SYSTEM_TEAMPROJECT</c>.</param>
/// <param name="RepositoryId"><c>BUILD_REPOSITORY_ID</c>.</param>
/// <param name="Token">
/// <c>SYSTEM_ACCESSTOKEN</c>, which pipelines must map into the step's environment explicitly
/// (<c>env: SYSTEM_ACCESSTOKEN: $(System.AccessToken)</c>); null when they don't.
/// </param>
/// <param name="PullRequestId"><c>SYSTEM_PULLREQUEST_PULLREQUESTID</c> in pull request builds.</param>
/// <param name="SourcesDirectory"><c>BUILD_SOURCESDIRECTORY</c>: the repository root, which diff paths are relative to.</param>
internal sealed record AzureDevOpsContext(
    Uri CollectionUrl, string Project, string RepositoryId, string? Token, string? PullRequestId, string? SourcesDirectory)
{
    /// <returns>Null outside Azure Pipelines, and for repositories not in Azure Repos (e.g. GitHub ones).</returns>
    public static AzureDevOpsContext? Detect(CliEnvironment environment)
    {
        if (!string.Equals(environment.Get("TF_BUILD"), "true", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(environment.Get("BUILD_REPOSITORY_PROVIDER"), "TfsGit", StringComparison.OrdinalIgnoreCase)
            || !Uri.TryCreate(environment.Get("SYSTEM_COLLECTIONURI"), UriKind.Absolute, out var collection)
            || environment.Get("SYSTEM_TEAMPROJECT") is not { } project
            || environment.Get("BUILD_REPOSITORY_ID") is not { } repository)
        {
            return null;
        }

        return new AzureDevOpsContext(
            collection,
            project,
            repository,
            environment.Get("SYSTEM_ACCESSTOKEN"),
            environment.Get("SYSTEM_PULLREQUEST_PULLREQUESTID"),
            environment.Get("BUILD_SOURCESDIRECTORY"));
    }
}
