namespace Backend.Services;

public interface ITranscriptQueue
{
    ValueTask EnqueueAsync(Guid transcriptId);
    ValueTask<Guid> DequeueAsync(CancellationToken ct);
}
