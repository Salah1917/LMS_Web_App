using System.Threading.Channels;

namespace Lms.Modules.Media.Services;

/// <summary>Channel-backed transcoding queue for the modular monolith.</summary>
public sealed class InMemoryTranscodingQueue : ITranscodingQueue
{
    private readonly Channel<Guid> _jobs = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    public ValueTask EnqueueAsync(Guid lessonId, CancellationToken cancellationToken = default) =>
        _jobs.Writer.WriteAsync(lessonId, cancellationToken);

    public IAsyncEnumerable<Guid> ReadAsync(CancellationToken cancellationToken) =>
        _jobs.Reader.ReadAllAsync(cancellationToken);
}
