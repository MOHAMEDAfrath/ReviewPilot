using Microsoft.Extensions.Options;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.Webhooks;

public static class WebhookEndpoint
{
    public static void MapGitHubWebhook(this IEndpointRouteBuilder app)
    {
        app.MapPost("/webhooks/github", HandleAsync);
    }

    private static async Task<IResult> HandleAsync(
        HttpRequest request,
        IOptions<WebhookOptions> options,
        ReviewQueue queue,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        // Keep the exact bytes GitHub signed: no JSON parsing before the check.
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer, cancellationToken);
        var body = buffer.ToArray();

        string? signature = request.Headers["X-Hub-Signature-256"];
        if (!WebhookSignature.IsValid(body, signature, options.Value.WebhookSecret))
            return Results.Unauthorized();

        var eventName = request.Headers["X-GitHub-Event"].ToString();
        if (eventName == "pull_request")
        {
            if (PullRequestPayload.ToJob(body) is not { } job)
                return Results.BadRequest();

            // A 503 shows as failed in GitHub's Recent Deliveries, so it can be redelivered.
            if (!queue.TryAdd(job))
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        loggerFactory.CreateLogger("ReviewPilot.Webhooks").LogInformation(
            "Accepted GitHub event {Event}, delivery {DeliveryId}",
            eventName,
            request.Headers["X-GitHub-Delivery"].ToString());

        return Results.Accepted();
    }
}
