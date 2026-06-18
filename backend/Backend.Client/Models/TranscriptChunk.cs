// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength

using Pgvector;

namespace Backend.Client.Models;

public sealed class TranscriptChunk
{
    public const int MaxContentLength = 12_000;

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TranscriptId { get; set; }
    public Transcript Transcript { get; set; } = null!;

    public int ChunkIndex { get; set; }

    public string Content { get; set; } = string.Empty;

    public Vector? Embedding { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
