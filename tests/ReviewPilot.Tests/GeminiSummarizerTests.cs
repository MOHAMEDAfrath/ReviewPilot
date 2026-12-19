using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Tests;

public class GeminiSummarizerTests
{
    private readonly List<ChatMessage[]> _calls = [];
    private readonly Queue<Func<ChatResponse>> _replies = [];
    private readonly GeminiSummarizer _summarizer;

    public GeminiSummarizerTests()
    {
        var chatClient = new Mock<IChatClient>();
        chatClient
            .Setup(c => c.GetResponseAsync(
                It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<ChatOptions?>(), It.IsAny<CancellationToken>()))
            .Returns((IEnumerable<ChatMessage> messages, ChatOptions? _, CancellationToken _) =>
            {
                _calls.Add(messages.ToArray());
                try { return Task.FromResult(_replies.Dequeue()()); }
                catch (Exception error) { return Task.FromException<ChatResponse>(error); }
            });

        _summarizer = new GeminiSummarizer(
            chatClient.Object,
            Options.Create(new GeminiOptions { RetryDelay = TimeSpan.Zero }),
            NullLogger<GeminiSummarizer>.Instance);
    }

    [Fact]
    public void Prompt_has_been_written()
    {
        string prompt = SummaryPrompt.Text;

        Assert.False(string.IsNullOrWhiteSpace(prompt));
    }

    [Fact]
    public async Task Sends_the_prompt_as_system_and_the_diff_as_user()
    {
        _replies.Enqueue(() => Reply("A summary"));

        Assert.Equal("A summary", await _summarizer.SummarizeAsync("the diff"));

        var messages = Assert.Single(_calls);
        Assert.Equal([ChatRole.System, ChatRole.User], messages.Select(m => m.Role));
        Assert.Equal([SummaryPrompt.Text, "the diff"], messages.Select(m => m.Text));
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    public async Task Retries_when_Gemini_is_busy(int status)
    {
        _replies.Enqueue(() => throw new GeminiError(status));
        _replies.Enqueue(() => Reply("A summary"));

        Assert.Equal("A summary", await _summarizer.SummarizeAsync("the diff"));
        Assert.Equal(2, _calls.Count);
    }

    [Fact]
    public async Task Retries_once_after_a_timeout()
    {
        _replies.Enqueue(() => throw new TaskCanceledException());
        _replies.Enqueue(() => Reply("A summary"));

        Assert.Equal("A summary", await _summarizer.SummarizeAsync("the diff"));
        Assert.Equal(2, _calls.Count);
    }

    [Fact]
    public async Task Gives_up_after_a_second_timeout()
    {
        _replies.Enqueue(() => throw new TaskCanceledException());
        _replies.Enqueue(() => throw new GeminiError(503));
        _replies.Enqueue(() => throw new TaskCanceledException());

        await Assert.ThrowsAsync<TaskCanceledException>(() => _summarizer.SummarizeAsync("the diff"));
        Assert.Equal(3, _calls.Count);
    }

    [Fact]
    public async Task Does_not_retry_a_bad_request()
    {
        _replies.Enqueue(() => throw new GeminiError(400));

        await Assert.ThrowsAsync<GeminiError>(() => _summarizer.SummarizeAsync("the diff"));
        Assert.Single(_calls);
    }

    [Fact]
    public async Task Summary_cannot_notify_GitHub_users()
    {
        _replies.Enqueue(() => Reply("Thanks @octocat"));

        // Ordinal: the default comparison ignores the invisible character.
        Assert.DoesNotContain(
            "@octocat", await _summarizer.SummarizeAsync("the diff"), StringComparison.Ordinal);
    }

    private static ChatResponse Reply(string text) => new(new ChatMessage(ChatRole.Assistant, text));

    private sealed class GeminiError : ClientResultException
    {
        public GeminiError(int status) : base("Fake Gemini error") => Status = status;
    }
}
