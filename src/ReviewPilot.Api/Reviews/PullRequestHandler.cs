using ReviewPilot.Api.Analysis;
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
    IPullRequestReviews reviews) : IPullRequestHandler
{
    /// <summary>
    /// Reviews a pull request when it is opened: Roslyn finds the issues on changed lines,
    /// one Gemini call explains them, and the result is posted as a GitHub review.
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
        var review = await reviewer.ReviewAsync(diff, findings);
        await reviews.PostAsync(job, review);
    }
}
