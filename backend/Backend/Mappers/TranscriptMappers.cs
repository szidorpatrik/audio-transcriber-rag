using Backend.DTOs;
using Backend.Models;

namespace Backend.Mappers;

public static class TranscriptMappers
{
    public static Transcript ToEntity(this TranscriptCreateRequest req)
    {
        return new Transcript
        {
            Title = req.Title,
            Language = req.Language,
            Status = TranscriptStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public static TranscriptResponse ToResponse(this Transcript transcript)
    {
        return new TranscriptResponse
        {
            Id = transcript.Id,
            Title = transcript.Title,
            FileName = transcript.FileName,
            Language = transcript.Language,
            Description = transcript.Description,
            Content = transcript.Content,
            Summary = transcript.Summary,
            Status = transcript.Status,
            CreatedAt = transcript.CreatedAt,
            UpdatedAt = transcript.UpdatedAt,

            // Map the child collection safely using Linq
            BulletPoints = transcript.BulletPoints
                .Select(bp => bp.ToResponse())
                .ToList()
        };
    }

    public static TranscriptItemResponse ToItemResponse(this Transcript transcript)
    {
        return new TranscriptItemResponse
        {
            Id = transcript.Id,
            Title = transcript.Title,
            FileName = transcript.FileName,
            Language = transcript.Language,
            Description = transcript.Description,
            Status = transcript.Status,
            CreatedAt = transcript.CreatedAt,
            UpdatedAt = transcript.UpdatedAt
        };
    }
}
