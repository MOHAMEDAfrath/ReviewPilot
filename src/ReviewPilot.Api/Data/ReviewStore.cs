using Microsoft.EntityFrameworkCore;
using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.Data;

public interface IReviewStore
{
    /// <summary>Stores one posted review: the pull request, the findings, the comments and the cost.</summary>
    Task SaveAsync(PullRequestJob job, IReadOnlyList<Finding> findings, ReviewRun run);
}

public sealed class ReviewStore(IDbContextFactory<ReviewPilotDb> dbFactory, TimeProvider time) : IReviewStore
{
    /// <summary>Pure mapping, kept apart so it can be tested without a database.</summary>
    public static StoredReview ToStoredReview(
        PullRequestJob job, IReadOnlyList<Finding> findings, ReviewRun run, string promptVersion, DateTimeOffset now) =>
        new()
        {
            Owner = job.Owner,
            Repo = job.Repo,
            PullRequestNumber = job.Number,
            HeadSha = job.HeadSha,
            Model = run.Model,
            PromptVersion = promptVersion,
            Summary = run.Result.Summary,
            InputTokens = run.InputTokens,
            OutputTokens = run.OutputTokens,
            DurationMs = (long)run.Duration.TotalMilliseconds,
            CreatedAt = now,
            Findings = [.. findings.Select(f => new StoredFinding
            {
                Path = f.Path, Line = f.Line, RuleId = f.RuleId, Message = f.Message,
            })],
            Comments = [.. run.Result.Comments.Select(c => new StoredComment
            {
                Path = c.Path, Line = c.Line, RuleId = c.RuleId, Body = c.Body, Suggestion = c.Suggestion,
            })],
        };

    public async Task SaveAsync(PullRequestJob job, IReadOnlyList<Finding> findings, ReviewRun run)
    {
        // Like a "using" scope per review: the context lives only as long as this save.
        await using var db = await dbFactory.CreateDbContextAsync();
        db.Add(ToStoredReview(job, findings, run, ReviewPrompt.Version, time.GetUtcNow()));
        await db.SaveChangesAsync();
    }
}
