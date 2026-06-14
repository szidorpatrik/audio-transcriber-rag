using Models;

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