// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength

namespace Backend.Models;

public sealed class BulletPoint
{
    public const int MaxTitleLength = 200;
    public const int MaxContentLength = 10_000;

    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Position { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }
    public Guid TranscriptId { get; set; }
}
