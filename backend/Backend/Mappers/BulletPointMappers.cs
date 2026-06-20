using Backend.Client.DTOs;
using Backend.Client.Models;
using Backend.DTOs;

namespace Backend.Mappers;

public static class BulletPointMappers
{ 
    public static BulletPoint ToEntity(this BulletPointCreateRequest request)
    {
        return new BulletPoint
        {
            TranscriptId = request.TranscriptId,
            Title = request.Title,
            Content = request.Content,
            Position = request.Position,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public static BulletPointResponse ToResponse(this BulletPoint bulletPoint)
    {
        return new BulletPointResponse
        {
            Id = bulletPoint.Id,
            TranscriptId = bulletPoint.TranscriptId,
            Title = bulletPoint.Title,
            Content = bulletPoint.Content,
            Position = bulletPoint.Position,
            CreatedAt = bulletPoint.CreatedAt,
            UpdatedAt = bulletPoint.UpdatedAt
        };
    }
}
