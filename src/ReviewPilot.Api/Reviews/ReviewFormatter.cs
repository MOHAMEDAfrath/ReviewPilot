using Octokit;
using ReviewPilot.Api.Analysis;

namespace ReviewPilot.Api.Reviews;

/// <summary>Turns a review into the Markdown GitHub shows. Lines are separated by "\n".</summary>
public static class ReviewFormatter
{
    /// <summary>
    /// The text of one inline comment:
    /// <code>
    /// {Body}
    ///
    /// ```suggestion
    /// {Suggestion}
    /// ```
    ///
    /// &lt;sub&gt;{Severity} · {RuleId} · ReviewPilot&lt;/sub&gt;
    /// </code>
    /// The suggestion block is left out when there is no suggestion (null or blank), or when the
    /// suggestion contains ``` (it would close the block early). The suggestion is never trimmed:
    /// GitHub replaces the whole line with it, indentation included.
    /// </summary>
    public static string CommentBody(ReviewComment comment)
    {
        var footer = $"<sub>{RuleSeverity.For(comment.RuleId)} · {comment.RuleId} · ReviewPilot</sub>";
        bool hasSuggestions = !string.IsNullOrWhiteSpace(comment.Suggestion) && !comment.Suggestion.Contains("```");
        if (hasSuggestions)
        {
            return comment.Body + "\n\n" + "```suggestion\n" + comment.Suggestion + "\n```" + "\n\n" + footer;

        }
        return comment.Body + "\n\n" + footer;
    }

    /// <summary>
    /// The text of the review itself: the summary, a blank line, then
    /// "ReviewPilot found no issues on the changed lines." /
    /// "ReviewPilot found 1 issue on the changed lines." /
    /// "ReviewPilot found {n} issues on the changed lines."
    /// A follow-up review, after a push, says "{n} new issues since the last review." instead.
    /// </summary>
    public static string ReviewBody(ReviewResult review, bool isFollowUp)
    {
        var count = review.Comments.Count == 0 ? "no" : review.Comments.Count.ToString();
        var issues = review.Comments.Count == 1 ? "issue" : "issues";
        var countLine = isFollowUp
            ? $"ReviewPilot found {count} new {issues} since the last review."
            : $"ReviewPilot found {count} {issues} on the changed lines.";
        return review.Summary + "\n\n" + countLine;
    }

    /// <summary>
    /// How many of the reported issues are fixed, in one sentence. Null if none are:
    /// there is no good news to tell.
    /// </summary>
    public static string? FixedSentence(FixProgress progress)
    {
        // The first line that fits wins, so the order matters.
        return progress switch
        {
            { Fixed: 0 } => null,
            { Reported: 1 } => "The reported issue is fixed.",
            _ when progress.Fixed == progress.Reported => $"All {progress.Reported} reported issues are fixed.",
            { Fixed: 1 } => $"1 of {progress.Reported} reported issues is fixed.",
            _ => $"{progress.Fixed} of {progress.Reported} reported issues are fixed."
        };
    }

    /// <summary>
    /// Hidden in the limit message: GitHub doesn't show HTML comments, but the app can find it
    /// again, so it doesn't post the same message twice on one day.
    /// </summary>
    public const string LimitMarker = "<!-- reviewpilot:daily-limit -->";

    /// <summary>
    /// The message for a pull request that isn't reviewed because of the daily limit:
    /// what happened, a blank line, when reviews start again, a blank line, the marker.
    /// </summary>
    public static string LimitBody()
    {
        return "ReviewPilot has reached its daily limit, so this commit wasn't reviewed.\n\n" +
            "Pushes after 00:00 UTC are reviewed again, including the changes in this one.\n\n" +
            LimitMarker;
    }
}
