using Models;
using Models.DTOs;

namespace Backend.Mappers;

public static class TranscriptMappers
{
    public static Transcript ToEntity(this TranscriptCreateRequest req)
    {
        var title = req.Title == string.Empty ? req.FileName : req.Title;
        return new Transcript
        {
            Title = title,
            FileName = req.FileName,
            Language = req.Language,
            Status = TranscriptStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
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
}