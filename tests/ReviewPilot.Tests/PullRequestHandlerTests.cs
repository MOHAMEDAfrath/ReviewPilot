using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.Data;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Tests;

public class PullRequestHandlerTests
{
    private readonly Mock<IPullRequestSourceFiles> _sourceFiles = new();
    private readonly Mock<IPullRequestChanges> _changes = new();
    private readonly Mock<IRoslynReviewer> _roslyn = new();
    private readonly Mock<IPullRequestDiffs> _diffs = new();
    private readonly Mock<IPullRequestReviewer> _reviewer = new();
    private readonly Mock<IPullRequestReviews> _reviews = new();
    private readonly Mock<IReviewStore> _store = new();
    private readonly PullRequestHandler _handler;

    private static readonly SourceFile File = new("src/Order.cs", "class Order { }", new HashSet<int> { 1 });
    private static readonly Finding Finding = new("src/Order.cs", 1, "CA2200", "Re-throwing");
    private static readonly ReviewResult Review = new("A summary", []);
    private static readonly ReviewRun Run = new(Review, "gemini-test", 700, 150, TimeSpan.FromSeconds(2));

    public PullRequestHandlerTests()
    {
        _handler = new PullRequestHandler(
            _sourceFiles.Object, _changes.Object, _roslyn.Object, _diffs.Object, _reviewer.Object, _reviews.Object, _store.Object,
            Options.Create(new ReviewLimitOptions { PerOwnerPerDay = 10, TotalPerDay = 50 }),
            NullLogger<PullRequestHandler>.Instance);
    }

    [Fact]
    public async Task Reviews_an_opened_pull_request_from_files_to_posted_review()
    {
        var job = Job("opened");
        _sourceFiles.Setup(s => s.GetAsync(job)).ReturnsAsync([File]);
        _roslyn.Setup(r => r.AnalyzeAsync(new[] { File }, default)).ReturnsAsync([Finding]);
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _reviewer.Setup(r => r.ReviewAsync("the diff", new[] { Finding })).ReturnsAsync(Run);

        await _handler.HandleAsync(job);

        _reviews.Verify(r => r.PostAsync(job, Review, false), Times.Once);
        _reviews.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Stores_the_review_after_posting_it()
    {
        var job = Job("opened");
        SetUpAnOpenedPullRequest(job);
        var steps = new List<string>();
        _reviews.Setup(r => r.PostAsync(job, Review, false)).Callback(() => steps.Add("post")).Returns(Task.CompletedTask);
        _store.Setup(s => s.SaveAsync(job, new[] { Finding }, Run)).Callback(() => steps.Add("save")).Returns(Task.CompletedTask);

        await _handler.HandleAsync(job);

        Assert.Equal(["post", "save"], steps);
    }

    [Fact]
    public async Task Posts_and_stores_a_comment_without_its_broken_fix()
    {
        var job = Job("opened");
        SetUpAnOpenedPullRequest(job);
        var broken = new ReviewComment("src/Order.cs", 1, "CA2200", "Explanation", "class Order {{{");
        var expected = broken with { Suggestion = null };
        _reviewer.Setup(r => r.ReviewAsync("the diff", It.IsAny<IReadOnlyList<Finding>>()))
            .ReturnsAsync(Run with { Result = new ReviewResult("A summary", [broken]) });

        await _handler.HandleAsync(job);

        _reviews.Verify(r => r.PostAsync(job, It.Is<ReviewResult>(x => x.Comments.Single() == expected), false));
        _store.Verify(s => s.SaveAsync(job, It.IsAny<IReadOnlyList<Finding>>(),
            It.Is<ReviewRun>(x => x.Result.Comments.Single().Suggestion == null)));
    }

    [Fact]
    public async Task Stores_nothing_when_posting_fails()
    {
        var job = Job("opened");
        SetUpAnOpenedPullRequest(job);
        _reviews.Setup(r => r.PostAsync(job, Review, false)).ThrowsAsync(new InvalidOperationException("GitHub is down"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(job));

        _store.Verify(s => s.SaveAsync(
            It.IsAny<PullRequestJob>(), It.IsAny<IReadOnlyList<Finding>>(), It.IsAny<ReviewRun>()), Times.Never);
    }

    [Theory]
    [InlineData(9, 49, true)]   // the last one allowed
    [InlineData(10, 10, false)] // this owner's limit
    [InlineData(0, 50, false)]  // everyone's limit
    public async Task Stops_before_any_work_when_the_daily_limit_is_reached(int forOwner, int total, bool reviewed)
    {
        var job = Job("opened");
        SetUpAnOpenedPullRequest(job);
        _store.Setup(s => s.CountTodayAsync("octocat")).ReturnsAsync(new ReviewCounts(forOwner, total));

        await _handler.HandleAsync(job);

        _reviews.Verify(r => r.PostAsync(job, Review, false), reviewed ? Times.Once : Times.Never);
        _reviews.Verify(r => r.PostLimitNoticeAsync(job), reviewed ? Times.Never : Times.Once);
        if (!reviewed)
        {
            _sourceFiles.VerifyNoOtherCalls();
            _reviewer.VerifyNoOtherCalls();
        }
    }

    [Fact]
    public async Task A_failed_limit_message_does_no_harm()
    {
        var job = Job("opened");
        _store.Setup(s => s.CountTodayAsync("octocat")).ReturnsAsync(new ReviewCounts(10, 10));
        _reviews.Setup(r => r.PostLimitNoticeAsync(job)).ThrowsAsync(new InvalidOperationException("GitHub is down"));

        await _handler.HandleAsync(job); // doesn't throw

        _reviewer.VerifyNoOtherCalls();
        _store.Verify(s => s.SaveAsync(
            It.IsAny<PullRequestJob>(), It.IsAny<IReadOnlyList<Finding>>(), It.IsAny<ReviewRun>()), Times.Never);
    }

    [Fact]
    public async Task A_push_over_the_limit_gets_the_limit_message()
    {
        SetUpAPush();
        SetUpChangesSince("old", Lines("src/Order.cs", 1));
        _store.Setup(s => s.CountTodayAsync("octocat")).ReturnsAsync(new ReviewCounts(10, 10));

        await AssertPushIsReviewedAsync(false);

        _reviews.Verify(r => r.PostLimitNoticeAsync(PushJob), Times.Once);
    }

    [Fact]
    public async Task Does_not_review_the_same_pull_request_twice()
    {
        var job = Job("opened");
        SetUpAnOpenedPullRequest(job);
        _store.Setup(s => s.LastReviewedShaAsync("octocat", "test-repo", 42)).ReturnsAsync("abc123");

        await _handler.HandleAsync(job);

        _sourceFiles.VerifyNoOtherCalls();
        _reviewer.VerifyNoOtherCalls();
        _reviews.VerifyNoOtherCalls();
    }

    private void SetUpAnOpenedPullRequest(PullRequestJob job)
    {
        _sourceFiles.Setup(s => s.GetAsync(job)).ReturnsAsync([File]);
        _roslyn.Setup(r => r.AnalyzeAsync(It.IsAny<IReadOnlyList<SourceFile>>(), default)).ReturnsAsync([Finding]);
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _reviewer.Setup(r => r.ReviewAsync("the diff", It.IsAny<IReadOnlyList<Finding>>())).ReturnsAsync(Run);
    }

    [Fact]
    public async Task Calls_Gemini_once_per_pull_request()
    {
        var job = Job("opened");
        _sourceFiles.Setup(s => s.GetAsync(job)).ReturnsAsync([File]);
        _roslyn.Setup(r => r.AnalyzeAsync(It.IsAny<IReadOnlyList<SourceFile>>(), default)).ReturnsAsync([Finding]);
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _reviewer.Setup(r => r.ReviewAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Finding>>())).ReturnsAsync(Run);

        await _handler.HandleAsync(job);

        _reviewer.Verify(r => r.ReviewAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Finding>>()), Times.Once);
    }

    [Fact]
    public async Task Posts_nothing_when_Gemini_fails()
    {
        var job = Job("opened");
        _sourceFiles.Setup(s => s.GetAsync(job)).ReturnsAsync([File]);
        _roslyn.Setup(r => r.AnalyzeAsync(It.IsAny<IReadOnlyList<SourceFile>>(), default)).ReturnsAsync([Finding]);
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _reviewer.Setup(r => r.ReviewAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Finding>>()))
            .ThrowsAsync(new InvalidOperationException("Gemini is down"));

        // The worker catches and logs this, so the handler should let it through.
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(job));

        _reviews.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("labeled")]
    [InlineData("edited")]
    public async Task Does_nothing_for_other_actions(string action)
    {
        await _handler.HandleAsync(Job(action));

        _sourceFiles.VerifyNoOtherCalls();
        _roslyn.VerifyNoOtherCalls();
        _diffs.VerifyNoOtherCalls();
        _reviewer.VerifyNoOtherCalls();
        _reviews.VerifyNoOtherCalls();
    }

    [Fact]
    public void Keeps_the_most_serious_findings_when_there_are_too_many()
    {
        var low = Enumerable.Range(1, 30).Select(line => new Finding("A.cs", line, "CA1869", "Low"));
        var critical = new Finding("Z.cs", 1, "CA2100", "Critical");

        var kept = PullRequestHandler.MostSerious([.. low, critical]);

        Assert.Equal(PullRequestHandler.MaxFindings, kept.Count);
        Assert.Equal(critical, kept[^1]);                                   // kept, still in its place
        Assert.Equal(Enumerable.Range(1, 19), kept.SkipLast(1).Select(f => f.Line)); // then the first ones
    }

    // ---- Pushes: File has one changed line, 1. The last review was of commit "old". ----

    private static readonly PullRequestJob PushJob = Job("synchronize") with { Before = "before" };

    private void SetUpAPush(string? lastSha = "old", string head = "abc123")
    {
        SetUpAnOpenedPullRequest(PushJob);
        _store.Setup(s => s.LastReviewedShaAsync("octocat", "test-repo", 42)).ReturnsAsync(lastSha);
        _changes.Setup(c => c.GetHeadShaAsync(PushJob)).ReturnsAsync(head);
        // Like Roslyn: a finding only if its line counts as changed.
        _roslyn.Setup(r => r.AnalyzeAsync(It.IsAny<IReadOnlyList<SourceFile>>(), default))
            .ReturnsAsync((IReadOnlyList<SourceFile> files, CancellationToken _) =>
                files.Any(f => f.ChangedLines.Contains(1)) ? [Finding] : []);
    }

    private void SetUpChangesSince(string sha, IReadOnlyDictionary<string, IReadOnlySet<int>>? lines) =>
        _changes.Setup(c => c.GetChangedLinesAsync(PushJob, sha)).ReturnsAsync(lines);

    private static Dictionary<string, IReadOnlySet<int>> Lines(string path, params int[] lines) =>
        new() { [path] = lines.ToHashSet() };

    private async Task AssertPushIsReviewedAsync(bool reviewed, bool isFollowUp = true)
    {
        await _handler.HandleAsync(PushJob);

        var times = reviewed ? Times.Once() : Times.Never();
        _reviewer.Verify(r => r.ReviewAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Finding>>()), times);
        _reviews.Verify(r => r.PostAsync(PushJob, Review, isFollowUp), times);
        _store.Verify(s => s.SaveAsync(PushJob, It.IsAny<IReadOnlyList<Finding>>(), Run), times);
    }

    [Theory]
    [InlineData("src/Order.cs", 1, true)]
    [InlineData("src/Order.cs", 2, false)]  // the problem is on an old line: it already has a comment
    [InlineData("src/Basket.cs", 1, false)] // another file
    public async Task After_a_push_only_new_lines_are_reviewed(string path, int line, bool reviewed)
    {
        SetUpAPush();
        SetUpChangesSince("old", Lines(path, line));

        await AssertPushIsReviewedAsync(reviewed);
    }

    [Fact]
    public async Task A_push_to_a_pull_request_without_a_review_gets_a_full_review()
    {
        SetUpAPush(lastSha: null);

        await AssertPushIsReviewedAsync(true, isFollowUp: false);
    }

    [Fact]
    public async Task A_commit_that_was_already_reviewed_is_skipped()
    {
        SetUpAPush(lastSha: "abc123");

        await AssertPushIsReviewedAsync(false);
    }

    [Fact]
    public async Task A_push_is_skipped_when_there_is_a_newer_one()
    {
        SetUpAPush(head: "newer");
        SetUpChangesSince("old", Lines("src/Order.cs", 1));

        await AssertPushIsReviewedAsync(false);
    }

    [Fact]
    public async Task A_force_push_is_skipped()
    {
        SetUpAPush();
        SetUpChangesSince("old", null);
        SetUpChangesSince("before", null);

        await AssertPushIsReviewedAsync(false);
    }

    [Fact]
    public async Task A_normal_push_after_a_force_push_is_reviewed()
    {
        SetUpAPush();
        SetUpChangesSince("old", null);
        SetUpChangesSince("before", Lines("src/Order.cs", 1));

        await AssertPushIsReviewedAsync(true);
    }

    [Fact]
    public void Only_lines_that_are_new_and_in_the_pull_request_are_kept()
    {
        var order = new SourceFile("Order.cs", "text", new HashSet<int> { 1, 2, 3 });
        var basket = new SourceFile("Basket.cs", "text", new HashSet<int> { 1 });

        // Lines 8 and 9 came with a merge of main.
        var files = PullRequestHandler.OnlyNewLines([order, basket], Lines("Order.cs", 2, 3, 8, 9));

        Assert.Equal(["Order.cs", "Basket.cs"], files.Select(f => f.Path));
        Assert.Equal([2, 3], files[0].ChangedLines.Order());
        Assert.Empty(files[1].ChangedLines);
    }

    private static PullRequestJob Job(string action) =>
        new(987, "octocat", "test-repo", 42, action, "abc123");
}
