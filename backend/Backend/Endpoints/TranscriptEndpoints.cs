using Backend.Client.DTOs;
using Backend.DTOs;
using Backend.Filters;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Pgvector.EntityFrameworkCore;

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

        group.MapPost("/{id:guid}/chat", ChatTranscriptAsync)
            .Produces<ChatResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/{id:guid}/download", DownloadFile)
            .WithTags("Transcripts")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/download-info", GetDownloadInfo)
            .Produces<DownloadInfoResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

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

    public static async Task<IResult> ChatTranscriptAsync(
        Guid id,
        ChatRequest request,
        ITranscriptService transcriptService,
        ILlmEngine llmEngine,
        CancellationToken ct)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return Results.BadRequest("Question block parameter cannot be empty.");
            }

            var response = await transcriptService.ChatTranscriptAsync(id, request, llmEngine, ct);
            return Results.Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new { Message = ex.Message });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500, title: "Error querying RAG knowledge base");
        }
    }

    public static async Task<IResult> GetDownloadInfo(
        Guid id,
        ITranscriptService transcriptService,
        CancellationToken ct)
    {
        var fileResult = await transcriptService
            .GetTranscriptFileForDownloadAsync(id, ct);

        if (fileResult is null)
        {
            return Results.NotFound(new
            {
                Message = "The requested media asset file does not exist."
            });
        }

        return Results.Ok(new DownloadInfoResponse(
            Exists: true,
            FileName: fileResult.Value.DownloadName));
    }

    public static async Task<IResult> DownloadFile(
        Guid id,
        ITranscriptService transcriptService,
        CancellationToken ct)
    {
        var fileResult = await transcriptService.GetTranscriptFileForDownloadAsync(id, ct);
        if (fileResult is null)
        {
            return Results.NotFound(new { Message = "The requested media asset file context does not exist." });
        }

        // Results.File automatically attaches the fileDownloadName parameter to the Content-Disposition header
        return Results.File(
            fileStream: fileResult.Value.Stream,
            contentType: "application/octet-stream",
            fileDownloadName: fileResult.Value.DownloadName
        );
    }
}
