namespace Backend.Client.DTOs;

public sealed class BulletPointResponse
{
    public Guid Id { get; set; } = Guid.Empty;
    public Guid TranscriptId { get; set; } = Guid.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}