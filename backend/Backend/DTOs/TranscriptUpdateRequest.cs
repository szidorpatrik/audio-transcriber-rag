using Backend.Client.Models;

namespace Backend.DTOs;

public sealed class TranscriptUpdateRequest
{
    public string Title { get; set; } = string.Empty;
    public Language Language { get; set; } = Language.Auto;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ContentRaw { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
}
