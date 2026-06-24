namespace Backend.Client.Models;

/// <summary>
/// Matching structural layout for standard .NET Core ProblemDetails (RFC 7807)
/// </summary>
public sealed class RfcProblemDetails
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

