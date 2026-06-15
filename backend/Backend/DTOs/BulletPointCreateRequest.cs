namespace Backend.DTOs;

public sealed class BulletPointCreateRequest
{
    public Guid TranscriptId { get; set; } = Guid.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Position { get; set; }
}
