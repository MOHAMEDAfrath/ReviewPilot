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
    /// <summary>More comments than this would hide the important ones, and make Gemini's answer too long.</summary>
    public const int MaxFindings = 20;

    /// <summary>
    /// Reviews a pull request when it is opened: Roslyn finds the issues on changed lines,
    /// one Gemini call explains them, Roslyn checks the suggested fixes, the result is posted as a GitHub review and then stored.
    /// Does nothing for other actions, or when today's limit is reached.
    /// </summary>
    public async Task HandleAsync(PullRequestJob job)
    {
        // Check first, then do the expensive work.
        if (job.Action != "opened")
            return;

        if (await store.LastReviewedShaAsync(job.Owner, job.Repo, job.Number) is not null)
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
        var findings = MostSerious(await roslyn.AnalyzeAsync(files));
        var diff = await diffs.GetAsync(job);
        var run = await reviewer.ReviewAsync(diff, findings);

        // One click on GitHub puts a fix into the code, so only post fixes that work.
        var checkedReview = await SuggestionChecker.RemoveBrokenAsync(run.Result, files, roslyn);
        run = run with { Result = checkedReview };

        await reviews.PostAsync(job, run.Result);

        // Saved after posting: if saving fails, the review is still on GitHub and the worker
        // logs the error. No retry, so a pull request is never reviewed twice.
        await store.SaveAsync(job, findings, run);
    }

    /// <summary>The most serious findings, at most <see cref="MaxFindings"/>, in their original order.</summary>
    public static IReadOnlyList<Finding> MostSerious(IReadOnlyList<Finding> findings)
    {
        // OrderByDescending is stable: equally serious findings keep the order of the files.
        var keep = findings.OrderByDescending(f => RuleSeverity.For(f.RuleId)).Take(MaxFindings).ToHashSet();
        return [.. findings.Where(keep.Contains)];
    }
}
