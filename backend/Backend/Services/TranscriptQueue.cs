using System.Threading.Channels;

namespace Backend.Services;

public interface ITranscriptQueue
{
    ValueTask EnqueueAsync(Guid transcriptId);
    ValueTask<Guid> DequeueAsync(CancellationToken ct);
}

public sealed class TranscriptQueue : ITranscriptQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false
    });

    public ValueTask EnqueueAsync(Guid transcriptId) => _channel.Writer.WriteAsync(transcriptId);

    public ValueTask<Guid> DequeueAsync(CancellationToken ct) => _channel.Reader.ReadAsync(ct);
}
