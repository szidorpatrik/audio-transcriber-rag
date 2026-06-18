using Backend.Client.DTOs;
using Backend.Client.Models;
using Backend.DTOs;

namespace Backend.Mappers;

public static class TranscriptMappers
{
    public static Transcript ToEntity(this TranscriptCreateRequest req, string secureFileName)
    {
        return new Transcript
        {
            Title = string.IsNullOrWhiteSpace(req.Title) ? req.File.FileName : req.Title,
            FileName = secureFileName,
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
                .OrderBy(bp => bp.Position)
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
