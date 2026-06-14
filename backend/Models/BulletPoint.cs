namespace Models;

public sealed class BulletPoint
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int TranscriptId { get; set; }
}