using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.GitHub;

public interface IPullRequestComments
{
    /// <summary>Posts a comment on the pull request the job is about.</summary>
    Task PostAsync(PullRequestJob job, string body);
}
