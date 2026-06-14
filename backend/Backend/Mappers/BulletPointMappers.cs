using Backend.DTOs;
using Backend.Models;

namespace Backend.Mappers;

public static class BulletPointMappers
{
    public static BulletPointResponse ToResponse(this BulletPoint bulletPoint)
    {
        return new BulletPointResponse
        {
            Id = bulletPoint.Id,
            Title = bulletPoint.Title,
            Content = bulletPoint.Content
        };
    }
}