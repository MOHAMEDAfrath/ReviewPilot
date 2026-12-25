using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Polly;

namespace ReviewPilot.Api.Reviews;

public interface IPullRequestSummarizer
{
    /// <summary>Returns a summary that is ready to post as a comment.</summary>
    Task<string> SummarizeAsync(string diff);
}

public sealed class GeminiSummarizer : IPullRequestSummarizer
{
    private readonly IChatClient _chatClient;
    private readonly ILogger<GeminiSummarizer> _logger;
    private readonly ResiliencePipeline _retry;

    public GeminiSummarizer(
        IChatClient chatClient, IOptions<GeminiOptions> options, ILogger<GeminiSummarizer> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
        _retry = GeminiRetry.Create(options.Value, logger);
    }

    public async Task<string> SummarizeAsync(string diff)
    {
        List<ChatMessage> messages =
        [
            new(ChatRole.System, SummaryPrompt.Text),
            new(ChatRole.User, diff)
        ];

        ChatResponse response;
        try
        {
            response = await _retry.ExecuteAsync(async token =>
                await _chatClient.GetResponseAsync(messages, cancellationToken: token));
        }
        catch (ClientResultException ex)
        {
            // The exception message has only the status code; the body says what went wrong.
            _logger.LogError("Gemini returned {Status}: {Body}",
                ex.Status, ex.GetRawResponse()?.Content);
            throw;
        }

        if (string.IsNullOrWhiteSpace(response.Text))
            throw new InvalidOperationException("Gemini returned an empty summary.");

        return GeminiRetry.DefuseMentions(response.Text);
    }
}
