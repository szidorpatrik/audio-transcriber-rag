using Backend.Client.DTOs;
using Backend.DTOs;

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
