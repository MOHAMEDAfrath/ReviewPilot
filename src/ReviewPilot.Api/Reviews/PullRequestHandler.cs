using ReviewPilot.Api.GitHub;

namespace ReviewPilot.Api.Reviews;

public interface IPullRequestHandler
{
    Task HandleAsync(PullRequestJob job);
}

public sealed class PullRequestHandler(IPullRequestComments comments) : IPullRequestHandler
{
    /// <summary>
    /// Posts "Hello from ReviewPilot" when a pull request is opened.
    /// Does nothing for actions that don't need a comment.
    /// </summary>
    public async Task HandleAsync(PullRequestJob job)
    {
        if (job.Action == "opened")
        {
            await comments.PostAsync(job, "Hello from ReviewPilot");
        }
    }
}
