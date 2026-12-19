using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReviewPilot.Tests;

/// <summary>Starts the API in memory with a fake webhook secret.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    // Public example value from GitHub's webhook documentation, not a real secret.
    public const string WebhookSecret = "It's a Secret to Everybody";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("GitHub:WebhookSecret", WebhookSecret);
    }
}
