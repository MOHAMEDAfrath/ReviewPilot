using Moq;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Tests;

public class PullRequestHandlerTests
{
    private readonly Mock<IPullRequestComments> _comments = new();

    [Fact]
    public async Task Posts_hello_when_a_pull_request_is_opened()
    {
        var job = Job("opened");

        await new PullRequestHandler(_comments.Object).HandleAsync(job);

        _comments.Verify(c => c.PostAsync(job, "Hello from ReviewPilot"), Times.Once);
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("labeled")]
    [InlineData("edited")]
    public async Task Stays_quiet_for_other_actions(string action)
    {
        await new PullRequestHandler(_comments.Object).HandleAsync(Job(action));

        _comments.VerifyNoOtherCalls();
    }

    private static PullRequestJob Job(string action) =>
        new(987, "octocat", "test-repo", 42, action);
}
