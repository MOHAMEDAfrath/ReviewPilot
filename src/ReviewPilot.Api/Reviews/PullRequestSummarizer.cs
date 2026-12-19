using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;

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
        _retry = new ResiliencePipelineBuilder()
            // No answer in time: try once more only, because each timeout holds up the queue.
            // This comes first so it wraps the other retry: at most two timeouts per summary.
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<TaskCanceledException>(),
                MaxRetryAttempts = 1,
                Delay = options.Value.RetryDelay,
                OnRetry = args =>
                {
                    logger.LogWarning("Gemini did not answer in time; last try in {Delay}", args.RetryDelay);
                    return default;
                }
            })
            .AddRetry(new RetryStrategyOptions
            {
                // Only "too many requests" and "overloaded": other errors won't fix themselves.
                ShouldHandle = new PredicateBuilder()
                    .Handle<ClientResultException>(ex => ex.Status is 429 or 503),
                MaxRetryAttempts = 3,
                Delay = options.Value.RetryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = args =>
                {
                    logger.LogWarning("Gemini returned {Status}; retry {Attempt} in {Delay}",
                        (args.Outcome.Exception as ClientResultException)?.Status,
                        args.AttemptNumber + 1,
                        args.RetryDelay);
                    return default;
                }
            })
            .Build();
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

        // An invisible space after "@" stops the summary from notifying GitHub users,
        // for example if a diff tricks the model into mentioning someone.
        return response.Text.Replace("@", "@\u200B");
    }
}
