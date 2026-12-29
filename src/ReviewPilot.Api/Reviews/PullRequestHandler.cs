using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.Data;
using ReviewPilot.Api.GitHub;

namespace ReviewPilot.Api.Reviews;

public interface IPullRequestHandler
{
    Task HandleAsync(PullRequestJob job);
}

public sealed class PullRequestHandler(
    IPullRequestSourceFiles sourceFiles,
    IRoslynReviewer roslyn,
    IPullRequestDiffs diffs,
    IPullRequestReviewer reviewer,
    IPullRequestReviews reviews,
    IReviewStore store) : IPullRequestHandler
{
    /// <summary>
    /// Reviews a pull request when it is opened: Roslyn finds the issues on changed lines,
    /// one Gemini call explains them, the result is posted as a GitHub review and then stored.
    /// Does nothing for other actions.
    /// </summary>
    public async Task HandleAsync(PullRequestJob job)
    {
        // Check first, then do the expensive work.
        if (job.Action != "opened")
            return;

        var files = await sourceFiles.GetAsync(job);
        var findings = await roslyn.AnalyzeAsync(files);
        var diff = await diffs.GetAsync(job);
        var run = await reviewer.ReviewAsync(diff, findings, files);
        await reviews.PostAsync(job, run.Result);

        // Saved after posting: if saving fails, the review is still on GitHub and the worker
        // logs the error. No retry, so a pull request is never reviewed twice.
        await store.SaveAsync(job, findings, run);
    }
}
