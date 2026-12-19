using System.Text.Json;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Api.Webhooks;

/// <summary>The few fields we use from GitHub's pull_request event.</summary>
public sealed record PullRequestPayload(
    string? Action,
    int Number,
    PullRequestPayload.InstallationInfo? Installation,
    PullRequestPayload.RepositoryInfo? Repository)
{
    public sealed record InstallationInfo(long Id);
    public sealed record RepositoryInfo(string? Name, OwnerInfo? Owner, bool? Private);
    public sealed record OwnerInfo(string? Login);

    /// <summary>False unless GitHub says the repository is public.</summary>
    public bool IsPublic => Repository?.Private is false;

    /// <summary>Returns null if the body isn't valid JSON.</summary>
    public static PullRequestPayload? Parse(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<PullRequestPayload>(body, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Returns null if a field we need is missing.</summary>
    public PullRequestJob? ToJob() =>
        this is
        {
            Action: { } action,
            Number: > 0 and var number,
            Installation.Id: var installationId,
            Repository: { Name: { } repo, Owner.Login: { } owner }
        }
            ? new PullRequestJob(installationId, owner, repo, number, action)
            : null;
}
