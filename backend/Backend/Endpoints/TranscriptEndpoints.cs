using Backend.Client.DTOs;
using Backend.DTOs;
using Backend.Filters;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Endpoints;

public static class TranscriptEndpoints
{
    public static IEndpointRouteBuilder MapTranscriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/transcripts")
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

    public static async Task<IResult> GetTranscripts(ITranscriptService transcriptService, CancellationToken ct)
    {
        var response = await transcriptService.GetAllTranscriptsAsync(ct);
        return Results.Ok(response);
    }

    public static async Task<IResult> GetTranscriptById(Guid id, ITranscriptService transcriptService,
        CancellationToken ct)
    {
        var response = await transcriptService.GetTranscriptByIdAsync(id, ct);
        return response is null
            ? Results.NotFound(new { Message = "Transcript not found." })
            : Results.Ok(response);
    }

    public static async Task<IResult> CreateTranscript(
        [FromForm]
        TranscriptCreateRequest request,
        ITranscriptService transcriptService,
        CancellationToken ct)
    {
        try
        {
            var response = await transcriptService.CreateTranscriptAsync(request, ct);
            return Results.Accepted($"/transcripts/{response.Id}", response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error creating transcript");
        }
    }

    public static async Task<IResult> UpdateTranscript(
        Guid id,
        TranscriptUpdateRequest request,
        ITranscriptService transcriptService,
        CancellationToken ct)
    {
        try
        {
            var response = await transcriptService.UpdateTranscriptAsync(id, request, ct);
            return response is null
                ? Results.NotFound(new { Message = "Transcript not found." })
                : Results.Ok(response);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error updating transcript.");
        }
    }

    public static async Task<IResult> DeleteTranscript(Guid id, ITranscriptService transcriptService,
        CancellationToken ct)
    {
        try
        {
            var succeeded = await transcriptService.DeleteTranscriptAsync(id, ct);
            return !succeeded
                ? Results.NotFound(new { Message = "Transcript not found." })
                : Results.NoContent();
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error deleting transcript.");
        }
    }
}
