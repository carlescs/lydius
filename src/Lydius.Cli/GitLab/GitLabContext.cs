using System.Globalization;

namespace Lydius.Cli.GitLab;

/// <summary>A GitLab CI job, from its predefined variables.</summary>
/// <param name="Project">The project's numeric ID (<c>CI_PROJECT_ID</c>).</param>
/// <param name="ApiUrl">The v4 API root (<c>CI_API_V4_URL</c>).</param>
/// <param name="Token">
/// <c>LYDIUS_GITLAB_TOKEN</c> (or <c>GITLAB_TOKEN</c>): a project, group or personal access token with the
/// <c>api</c> scope. The job's own <c>CI_JOB_TOKEN</c> cannot write notes. Null when neither is set.
/// </param>
/// <param name="MergeRequestIid">The merge request's number in merge request pipelines (<c>CI_MERGE_REQUEST_IID</c>).</param>
/// <param name="PipelineId"><c>CI_PIPELINE_ID</c>, to attach the commit status to the running pipeline.</param>
/// <param name="ProjectDir"><c>CI_PROJECT_DIR</c>: the repository root, which diff paths are relative to.</param>
internal sealed record GitLabContext(
    string Project, Uri ApiUrl, string? Token, int? MergeRequestIid, long? PipelineId, string? ProjectDir)
{
    public const string TokenVariable = "LYDIUS_GITLAB_TOKEN";

    /// <returns>Null outside GitLab CI.</returns>
    public static GitLabContext? Detect(CliEnvironment environment)
    {
        if (!string.Equals(environment.Get("GITLAB_CI"), "true", StringComparison.OrdinalIgnoreCase)
            || environment.Get("CI_PROJECT_ID") is not { } project
            || !Uri.TryCreate(environment.Get("CI_API_V4_URL"), UriKind.Absolute, out var apiUrl))
        {
            return null;
        }

        return new GitLabContext(
            project,
            apiUrl,
            environment.Get(TokenVariable) ?? environment.Get("GITLAB_TOKEN"),
            int.TryParse(environment.Get("CI_MERGE_REQUEST_IID"), NumberStyles.None, CultureInfo.InvariantCulture, out var iid) ? iid : null,
            long.TryParse(environment.Get("CI_PIPELINE_ID"), NumberStyles.None, CultureInfo.InvariantCulture, out var pipeline) ? pipeline : null,
            environment.Get("CI_PROJECT_DIR"));
    }
}
