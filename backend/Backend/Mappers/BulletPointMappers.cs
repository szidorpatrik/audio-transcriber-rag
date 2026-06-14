using Backend.Models;
using Models;
using Models.DTOs;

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