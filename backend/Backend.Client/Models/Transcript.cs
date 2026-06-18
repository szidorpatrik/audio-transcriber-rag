// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength

namespace Backend.Client.Models;

public sealed class Transcript
{
    public const int MaxTitleLength = 200;
    public const int MaxFileNameLength = 255;
    public const int MaxDescriptionLength = 10_000;
    public const int MaxContentLength = 5_000_000;
    public const int MaxSummaryLength = 100_000;

    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public Language Language { get; set; } = Language.Auto;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ContentRaw { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<BulletPoint> BulletPoints { get; set; } = [];
    public List<TranscriptChunk> Chunks { get; set; } = [];
    public TranscriptStatus Status { get; set; } = TranscriptStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
