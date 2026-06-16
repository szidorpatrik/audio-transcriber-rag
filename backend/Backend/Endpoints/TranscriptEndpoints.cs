using Microsoft.EntityFrameworkCore;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Backend.Filters;

namespace Backend.Endpoints;

public static class TranscriptEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transcripts")
            .WithTags("Transcripts");

        group.MapGet("/", GetTranscripts);
        group.MapGet("/{id:guid}", GetTranscriptById);

        group.MapPost("/", CreateTranscript)
            .AddEndpointFilter<ValidationFilter<TranscriptCreateRequest>>();

        group.MapPut("/{id:guid}", UpdateTranscript)
            .AddEndpointFilter<ValidationFilter<TranscriptUpdateRequest>>();

        group.MapDelete("/{id:guid}", DeleteTranscript);

        return app;
    }

    // GET all transcripts
    public static async Task<IResult> GetTranscripts(AppDbContext db)
    {
        var transcripts = await db.Transcripts.AsNoTracking().ToListAsync();
        var response = transcripts.Select(t => t.ToItemResponse());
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

            return Results.Accepted($"/api/transcripts/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating transcript.");
        }
    }

    public static async Task<IResult> UpdateTranscript(Guid id, TranscriptUpdateRequest request, AppDbContext db)
    {
        try
        {
            var transcript = await db.Transcripts.FindAsync(id);

            if (transcript is null)
            {
                return Results.NotFound(new { Message = "Transcript not found." });
            }

            transcript.Title = request.Title;
            transcript.Language = request.Language;
            transcript.Description = request.Description;
            transcript.Content = request.Content;
            transcript.ContentRaw = request.ContentRaw;
            transcript.Summary = request.Summary;
            transcript.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();

            return Results.Ok(transcript.ToResponse());
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error updating transcript.");
        }
    }

    public static async Task<IResult> DeleteTranscript(Guid id, AppDbContext db)
    {
        try
        {
            var transcript = await db.Transcripts.FindAsync(id);
            if (transcript is null)
            {
                return Results.NotFound(new { Message = "Transcript not found." });
            }

            db.Transcripts.Remove(transcript);
            await db.SaveChangesAsync();

            return Results.NoContent();
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error deleting transcript.");
        }
    }
}
