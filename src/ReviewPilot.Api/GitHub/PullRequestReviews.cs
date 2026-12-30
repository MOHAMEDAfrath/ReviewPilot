using Octokit;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.GitHub;

public interface IPullRequestReviews
{
    /// <summary>Posts the review: its body plus one inline comment per finding.</summary>
    /// <param name="isFollowUp">True if the pull request was reviewed before, so this covers only new lines.</param>
    Task PostAsync(PullRequestJob job, ReviewResult review, bool isFollowUp);
}

/// <summary>
/// The body of POST /repos/{owner}/{repo}/pulls/{number}/reviews.
/// Octokit's JSON serializer writes these names in snake_case (commit_id, ...).
/// </summary>
public sealed record ReviewRequest(
    string CommitId, string Event, string Body, IReadOnlyList<ReviewRequestComment> Comments);

/// <param name="Side">"RIGHT" is the new version of the file, where Roslyn's lines are.</param>
public sealed record ReviewRequestComment(string Path, int Line, string Side, string Body);

public sealed class OctokitPullRequestReviews(GitHubAppAuth auth) : IPullRequestReviews
{
    public static ReviewRequest BuildRequest(PullRequestJob job, ReviewResult review, bool isFollowUp) =>
        new(
            // The commit the lines belong to. If the author pushed since, GitHub still
            // knows where these lines were.
            CommitId: job.HeadSha,
            // COMMENT only: ReviewPilot never approves a PR or requests changes.
            Event: "COMMENT",
            Body: ReviewFormatter.ReviewBody(review, isFollowUp),
            Comments: [.. review.Comments.Select(c =>
                new ReviewRequestComment(c.Path, c.Line, "RIGHT", ReviewFormatter.CommentBody(c)))]);

    public async Task PostAsync(PullRequestJob job, ReviewResult review, bool isFollowUp)
    {
        var client = await auth.CreateInstallationClientAsync(job.InstallationId);

        // Octokit's DraftPullRequestReviewComment only supports the old "position" (an
        // offset inside the diff). GitHub now recommends line + side, so we post the request
        // ourselves through Octokit's connection: same auth, same JSON conventions.
        await client.Connection.Post<PullRequestReview>(
            ApiUrls.PullRequestReviews(job.Owner, job.Repo, job.Number),
            BuildRequest(job, review, isFollowUp),
            "application/vnd.github+json",
            "application/json",
            new Dictionary<string, string>(),
            CancellationToken.None);
    }
}
