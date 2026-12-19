using System.ComponentModel.DataAnnotations;

namespace ReviewPilot.Api.GitHub;

/// <summary>Bound from the "GitHub" configuration section.</summary>
public sealed class GitHubAppOptions
{
    [Required]
    public string ClientId { get; init; } = "";

    /// <summary>The full text of the .pem file GitHub generates.</summary>
    [Required]
    public string PrivateKey { get; init; } = "";
}
