using Moq;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Tests;

public class PullRequestHandlerTests
{
    private readonly Mock<IPullRequestDiffs> _diffs = new();
    private readonly Mock<IPullRequestSummarizer> _summarizer = new();
    private readonly Mock<IPullRequestComments> _comments = new();
    private readonly PullRequestHandler _handler;

    public PullRequestHandlerTests()
    {
        _handler = new PullRequestHandler(_diffs.Object, _summarizer.Object, _comments.Object);
    }

    [Fact]
    public async Task Posts_the_summary_when_a_pull_request_is_opened()
    {
        var job = Job("opened");
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _summarizer.Setup(s => s.SummarizeAsync("the diff")).ReturnsAsync("the summary");

        await _handler.HandleAsync(job);

        _comments.Verify(c => c.PostAsync(job, "the summary"), Times.Once);
        _comments.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Posts_nothing_when_the_summary_fails()
    {
        var job = Job("opened");
        _diffs.Setup(d => d.GetAsync(job)).ReturnsAsync("the diff");
        _summarizer.Setup(s => s.SummarizeAsync("the diff"))
            .ThrowsAsync(new InvalidOperationException("Gemini is down"));

        // The worker catches and logs this, so the handler should let it through.
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(job));

        _comments.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("labeled")]
    [InlineData("edited")]
    public async Task Does_nothing_for_other_actions(string action)
    {
        await _handler.HandleAsync(Job(action));

        _diffs.VerifyNoOtherCalls();
        _summarizer.VerifyNoOtherCalls();
        _comments.VerifyNoOtherCalls();
    }

    private static PullRequestJob Job(string action) =>
        new(987, "octocat", "test-repo", 42, action, "abc123");
}
