using ReviewPilot.Api.Webhooks;

var builder = WebApplication.CreateBuilder(args);

// ValidateOnStart: refuse to start without a webhook secret.
builder.Services.AddOptions<WebhookOptions>()
    .BindConfiguration("GitHub")
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGitHubWebhook();

app.Run();
