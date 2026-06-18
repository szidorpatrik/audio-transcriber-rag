using Backend.Client.Models;

namespace Backend.Client.DTOs;

public sealed class TranscriptResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public Language Language { get; set; } = Language.Auto;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public TranscriptStatus Status { get; set; }
    public List<BulletPointResponse> BulletPoints { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}