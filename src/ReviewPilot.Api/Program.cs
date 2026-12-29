using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.Data;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;
using ReviewPilot.Api.SignIn;
using ReviewPilot.Api.Webhooks;

var builder = WebApplication.CreateBuilder(args);

// ValidateOnStart: refuse to start if a secret or setting is missing.
builder.Services.AddOptions<WebhookOptions>()
    .BindConfiguration("GitHub")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<GitHubAppOptions>()
    .BindConfiguration("GitHub")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<GeminiOptions>()
    .BindConfiguration("Gemini")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ReviewLimitOptions>()
    .BindConfiguration("ReviewLimits")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<DatabaseOptions>()
    .BindConfiguration("ConnectionStrings")
    .ValidateDataAnnotations()
    .ValidateOnStart();

// A factory, not a scoped DbContext: the worker is a singleton, so it creates a short-lived
// context per review.
builder.Services.AddDbContextFactory<ReviewPilotDb>((services, options) =>
    ReviewPilotDb.Configure(options, services.GetRequiredService<IOptions<DatabaseOptions>>().Value.ReviewPilot));

builder.Services.AddGitHubSignIn();

// The dashboard runs on another origin (Vite locally, Cloudflare when deployed),
// so the browser needs CORS to read the API. Origins come from configuration.
builder.Services.AddCors(options => options.AddPolicy(ReviewEndpoints.CorsPolicy, policy => policy
    .WithOrigins(builder.Configuration.GetSection("Dashboard:Origins").Get<string[]>() ?? [])
    .WithMethods("GET")));

// The OpenAI library, pointed at Gemini's OpenAI-compatible endpoint.
builder.Services.AddSingleton<IChatClient>(services =>
{
    var gemini = services.GetRequiredService<IOptions<GeminiOptions>>().Value;
    return new ChatClient(
        gemini.Model,
        new ApiKeyCredential(gemini.ApiKey),
        new OpenAIClientOptions
        {
            Endpoint = new Uri(gemini.Endpoint),
            NetworkTimeout = TimeSpan.FromSeconds(90),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0) // Polly retries instead, and logs it
        }).AsIChatClient();
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<GitHubAppAuth>();
builder.Services.AddSingleton<IPullRequestDiffs, OctokitPullRequestDiffs>();
builder.Services.AddSingleton<IPullRequestSourceFiles, OctokitPullRequestSourceFiles>();
builder.Services.AddSingleton<IRoslynReviewer>(services =>
    RoslynReviewer.CreateDefault(services.GetRequiredService<ILogger<RoslynReviewer>>()));
builder.Services.AddSingleton<IPullRequestReviewer, GeminiReviewer>();
builder.Services.AddSingleton<IPullRequestReviews, OctokitPullRequestReviews>();
builder.Services.AddSingleton<IReviewStore, ReviewStore>();
builder.Services.AddSingleton<IPullRequestHandler, PullRequestHandler>();
builder.Services.AddSingleton<ReviewQueue>();
builder.Services.AddHostedService<ReviewWorker>();

var app = builder.Build();

app.UseCors();
app.UseGitHubSignIn();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGitHubWebhook();
app.MapReviewApi();
app.MapSignIn();

app.Run();
