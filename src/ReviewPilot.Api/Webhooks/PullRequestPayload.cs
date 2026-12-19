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
    public sealed record RepositoryInfo(string? Name, OwnerInfo? Owner);
    public sealed record OwnerInfo(string? Login);

    /// <summary>Returns null if the body isn't valid JSON or a field we need is missing.</summary>
    public static PullRequestJob? ToJob(byte[] body)
    {
        PullRequestPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PullRequestPayload>(body, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }

        return payload is
        {
            Action: { } action,
            Number: > 0 and var number,
            Installation.Id: var installationId,
            Repository: { Name: { } repo, Owner.Login: { } owner }
        }
            ? new PullRequestJob(installationId, owner, repo, number, action)
            : null;
    }
}
