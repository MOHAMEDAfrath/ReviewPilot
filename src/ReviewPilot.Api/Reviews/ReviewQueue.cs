using System.Threading.Channels;

namespace ReviewPilot.Api.Reviews;

/// <summary>What the background worker needs to know about a pull request event.</summary>
public sealed record PullRequestJob(
    long InstallationId, string Owner, string Repo, int Number, string Action);

/// <summary>In-memory queue: waiting jobs are lost if the app restarts.</summary>
public sealed class ReviewQueue
{
    private readonly Channel<PullRequestJob> _channel =
        Channel.CreateBounded<PullRequestJob>(100);

    public int Count => _channel.Reader.Count;

    /// <summary>Returns false if the queue is full.</summary>
    public bool TryAdd(PullRequestJob job) => _channel.Writer.TryWrite(job);

    public IAsyncEnumerable<PullRequestJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
