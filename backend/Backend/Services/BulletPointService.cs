using Backend.Client.DTOs;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public interface IBulletPointService
{
    Task<IEnumerable<BulletPointResponse>> GetAllBulletPointsAsync(CancellationToken ct = default);
    Task<BulletPointResponse?> GetBulletPointByIdAsync(Guid id, CancellationToken ct = default);
    Task<BulletPointResponse> CreateBulletPointAsync(BulletPointCreateRequest request, CancellationToken ct = default);

    Task<BulletPointResponse?> UpdateBulletPointAsync(Guid id, BulletPointUpdateRequest request,
        CancellationToken ct = default);

    Task<bool> DeleteBulletPointAsync(Guid id, CancellationToken ct = default);
}

public sealed class BulletPointService(AppDbContext db) : IBulletPointService
{
    public async Task<IEnumerable<BulletPointResponse>> GetAllBulletPointsAsync(CancellationToken ct = default)
    {
        var bulletPoints = await db.BulletPoints
            .AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .ToListAsync(ct);

        return bulletPoints.Select(bp => bp.ToResponse());
    }

    public async Task<BulletPointResponse?> GetBulletPointByIdAsync(Guid id, CancellationToken ct = default)
    {
        var bulletPoint = await db.BulletPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        return bulletPoint?.ToResponse();
    }

    public async Task<BulletPointResponse> CreateBulletPointAsync(BulletPointCreateRequest request,
        CancellationToken ct = default)
    {
        var newBulletPoint = request.ToEntity();

        db.BulletPoints.Add(newBulletPoint);
        await db.SaveChangesAsync(ct);

        return newBulletPoint.ToResponse();
    }

    public async Task<BulletPointResponse?> UpdateBulletPointAsync(Guid id, BulletPointUpdateRequest request,
        CancellationToken ct = default)
    {
        var bulletPoint = await db.BulletPoints
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        if (bulletPoint is null) return null;

        bulletPoint.Title = request.Title;
        bulletPoint.Content = request.Content;
        bulletPoint.Position = request.Position;
        bulletPoint.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return bulletPoint.ToResponse();
    }

    public async Task<bool> DeleteBulletPointAsync(Guid id, CancellationToken ct = default)
    {
        var bulletPoint = await db.BulletPoints
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        if (bulletPoint is null) return false;

        bulletPoint.DeletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }
}
