using Backend.Models;
using Models;

namespace Backend.DTOs;

public sealed class TranscriptCreateRequest
{
    public string Title { get; set; } = string.Empty;
    public Language Language { get; set; } = Language.Auto;
    public IFormFile File { get; set; } = null!;
}