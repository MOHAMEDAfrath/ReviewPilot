using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.GitHub;

public sealed class OctokitPullRequestComments(GitHubAppAuth auth) : IPullRequestComments
{
    public async Task PostAsync(PullRequestJob job, string body)
    {
        var client = await auth.CreateInstallationClientAsync(job.InstallationId);

        // GitHub treats a pull request as an issue for general comments.
        await client.Issue.Comment.Create(job.Owner, job.Repo, job.Number, body);
    }
}
