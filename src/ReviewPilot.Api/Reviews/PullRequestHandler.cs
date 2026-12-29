using Microsoft.Extensions.Options;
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
    IReviewStore store,
    IOptions<ReviewLimitOptions> limits,
    ILogger<PullRequestHandler> logger) : IPullRequestHandler
{
    /// <summary>
    /// Reviews a pull request when it is opened: Roslyn finds the issues on changed lines,
    /// one Gemini call explains them, the result is posted as a GitHub review and then stored.
    /// Does nothing for other actions, or when today's limit is reached.
    /// </summary>
    public async Task HandleAsync(PullRequestJob job)
    {
        // Check first, then do the expensive work.
        if (job.Action != "opened")
            return;

        if (await store.HasReviewAsync(job.Owner, job.Repo, job.Number))
        {
            logger.LogInformation(
            "Skipped {Owner}/{Repo}#{Number}: it already has a review",
            job.Owner, job.Repo, job.Number);
            return;
        }

        // The worker runs one job at a time, so no other review can slip in after this check.
        var today = await store.CountTodayAsync(job.Owner);
        if (limits.Value.IsReached(today))
        {
            logger.LogWarning(
                "Skipped {Owner}/{Repo}#{Number}: daily limit reached ({ForOwner} for this owner, {Total} in total)",
                job.Owner, job.Repo, job.Number, today.ForOwner, today.Total);
            return;
        }

        var files = await sourceFiles.GetAsync(job);
        var findings = await roslyn.AnalyzeAsync(files);
        var diff = await diffs.GetAsync(job);
        var run = await reviewer.ReviewAsync(diff, findings);
        await reviews.PostAsync(job, run.Result);

        // Saved after posting: if saving fails, the review is still on GitHub and the worker
        // logs the error. No retry, so a pull request is never reviewed twice.
        await store.SaveAsync(job, findings, run);
    }
}
