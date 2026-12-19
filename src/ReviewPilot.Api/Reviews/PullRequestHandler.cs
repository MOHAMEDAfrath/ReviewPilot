using ReviewPilot.Api.GitHub;

namespace ReviewPilot.Api.Reviews;

public interface IPullRequestHandler
{
    Task HandleAsync(PullRequestJob job);
}

public sealed class PullRequestHandler(
    IPullRequestDiffs diffs,
    IPullRequestSummarizer summarizer,
    IPullRequestComments comments) : IPullRequestHandler
{
    /// <summary>
    /// Posts an LLM-written summary when a pull request is opened.
    /// Does nothing for actions that don't need a comment.
    /// </summary>
    public async Task HandleAsync(PullRequestJob job)
    {
        if (job.Action == "opened")
        {
            var diff = await diffs.GetAsync(job);
            var summary = await summarizer.SummarizeAsync(diff);
            await comments.PostAsync(job, summary);
        }
    }
}
