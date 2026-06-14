using Microsoft.EntityFrameworkCore;
using Models;
using Models.DTOs;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Backend.Filters;

namespace Backend.Endpoints;

public static class TranscriptEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transcripts").WithTags("Transcripts");

        group.MapGet("/", GetTranscripts);
        group.MapGet("/{id:guid}", GetTranscriptById);
        
        group.MapPost("/", CreateTranscript)
            .AddEndpointFilter<ValidationFilter<TranscriptCreateRequest>>();

        return app;
    }

    // GET all transcripts
    public static async Task<IResult> GetTranscripts(AppDbContext db)
    {
        var transcripts = await db.Transcripts.AsNoTracking().ToListAsync();
        var response = transcripts.Select(t => t.ToResponse());
        return Results.Ok(response);
    }

    // GET a single transcript by ID, including its bullet points
    public static async Task<IResult> GetTranscriptById(Guid id, AppDbContext db)
    {
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Include(t => t.BulletPoints)
            .FirstOrDefaultAsync(x => x.Id == id);

        return transcript is null
            ? Results.NotFound()
            : Results.Ok(transcript.ToResponse());
    }

    public static async Task<IResult> CreateTranscript(TranscriptCreateRequest request, AppDbContext db)
    {
        try
        {
            var newTranscript = request.ToEntity();

            db.Transcripts.Add(newTranscript);
            await db.SaveChangesAsync();

            var response = newTranscript.ToResponse();

            return Results.Created($"/api/transcripts/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating transcript");
        }
    }
}