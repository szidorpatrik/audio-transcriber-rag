using Backend.Data;
using Backend.DTOs;
using Backend.Filters;
using Backend.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Endpoints;

public static class TranscriptEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transcripts")
            .WithTags("Transcripts");

        group.MapGet("/", GetTranscripts)
            .Produces<IEnumerable<TranscriptItemResponse>>();

        group.MapGet("/{id:guid}", GetTranscriptById)
            .Produces<TranscriptResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateTranscript)
            .AddEndpointFilter<ValidationFilter<TranscriptCreateRequest>>()
            .DisableAntiforgery()
            .Produces<TranscriptResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapPut("/{id:guid}", UpdateTranscript)
            .AddEndpointFilter<ValidationFilter<TranscriptUpdateRequest>>()
            .Produces<TranscriptResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapDelete("/{id:guid}", DeleteTranscript)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return app;
    }

    // GET all transcripts
    public static async Task<IResult> GetTranscripts(AppDbContext db)
    {
        var transcripts = await db.Transcripts
            .AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .ToListAsync();

        var response = transcripts.Select(t => t.ToItemResponse());
        return Results.Ok(response);
    }

    // GET a single transcript by ID, including its bullet points
    public static async Task<IResult> GetTranscriptById(Guid id, AppDbContext db)
    {
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Include(t => t.BulletPoints)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);

        return transcript is null
            ? Results.NotFound(new { Message = "Transcript not found." })
            : Results.Ok(transcript.ToResponse());
    }

    public static async Task<IResult> CreateTranscript([FromForm] TranscriptCreateRequest request, AppDbContext db)
    {
        try
        {
            // 1. Establish a physical target uploads folder inside the container
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            // 2. Build a unique secure storage name string to prevent file collision issues
            var uniqueId = Guid.NewGuid().ToString();
            var extension = Path.GetExtension(request.File.FileName);
            var secureFileName = $"{uniqueId}{extension}";
            var destinationPath = Path.Combine(uploadDir, secureFileName);

            // 3. Open a stream and write the binary form payload data to your volume storage
            await using (var stream = new FileStream(destinationPath, FileMode.Create))
            {
                await request.File.CopyToAsync(stream);
            }

            var newTranscript = request.ToEntity(secureFileName);

            db.Transcripts.Add(newTranscript);
            await db.SaveChangesAsync();

            var response = newTranscript.ToResponse();

            return Results.Accepted($"/api/transcripts/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating transcript");
        }
    }

    public static async Task<IResult> UpdateTranscript(Guid id, TranscriptUpdateRequest request, AppDbContext db)
    {
        try
        {
            var transcript = await db.Transcripts.FindAsync(id);

            if (transcript?.DeletedAt is null)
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
            if (transcript is null || transcript.DeletedAt is not null)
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
