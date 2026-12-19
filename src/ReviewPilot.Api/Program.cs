using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;
using ReviewPilot.Api.Webhooks;

var builder = WebApplication.CreateBuilder(args);

// ValidateOnStart: refuse to start if a GitHub secret is missing.
builder.Services.AddOptions<WebhookOptions>()
    .BindConfiguration("GitHub")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<GitHubAppOptions>()
    .BindConfiguration("GitHub")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<GitHubAppAuth>();
builder.Services.AddSingleton<IPullRequestComments, OctokitPullRequestComments>();
builder.Services.AddSingleton<IPullRequestHandler, PullRequestHandler>();
builder.Services.AddSingleton<ReviewQueue>();
builder.Services.AddHostedService<ReviewWorker>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGitHubWebhook();

app.Run();
