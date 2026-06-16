namespace Backend.DTOs;

public sealed class BulletPointUpdateRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Position { get; set; }
}
