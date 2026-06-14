namespace Backend.Endpoints;

public static class TranscriptEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transcripts").WithTags("Transcripts");
        group.MapGet("/", GetTranscripts);
        group.MapGet("/{id:int}", GetTranscriptById);

        return app;
    }

    public static IResult GetTranscripts()
    {
        var transcripts = new List<Transcript>()
        {
            new Transcript() { Id = 1 },
            new Transcript() { Id = 2 },
            new Transcript() { Id = 3 },
        };
        return Results.Ok(transcripts);
    }

    public static IResult GetTranscriptById(int id)
    {
        var transcripts = new List<Transcript>()
        {
            new Transcript() { Id = 1 },
            new Transcript() { Id = 2 },
            new Transcript() { Id = 3 },
        };

        if (transcripts.Find(x => x.Id == id) is { } transcript)
        {
            return Results.Ok(transcript);
        }

        return Results.NotFound();
    }
}

public sealed class Transcript
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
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

public sealed class BulletPoint
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int TranscriptId { get; set; }
}

public enum TranscriptStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
}