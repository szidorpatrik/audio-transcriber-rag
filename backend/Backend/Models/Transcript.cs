// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength

namespace Backend.Models;

public sealed class Transcript
{
    public const int MaxTitleLength = 200;
    public const int MaxFileNameLength = 255;
    public const int MaxDescriptionLength = 1000;
    public const int MaxContentLength = 2_000_000;
    public const int MaxSummaryLength = 50_000;

    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public Language Language { get; set; } = Language.Auto;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ContentRaw { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<BulletPoint> BulletPoints { get; set; } = new();
    public TranscriptStatus Status { get; set; } = TranscriptStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }
}
