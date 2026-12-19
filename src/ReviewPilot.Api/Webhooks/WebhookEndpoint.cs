using Microsoft.Extensions.Options;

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

        loggerFactory.CreateLogger("ReviewPilot.Webhooks").LogInformation(
            "Accepted GitHub event {Event}, delivery {DeliveryId}",
            request.Headers["X-GitHub-Event"].ToString(),
            request.Headers["X-GitHub-Delivery"].ToString());

        return Results.Accepted();
    }
}
