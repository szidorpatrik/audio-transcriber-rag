using Backend.Models;

namespace Backend.Services;

public interface ILlmEngine
{
    Task<string> CleanTranscriptAsync(string rawText, CancellationToken ct = default);
    Task<string> GenerateSummaryAsync(string cleanText, CancellationToken ct = default);
    Task<string> GenerateDescriptionAsync(string cleanText, CancellationToken ct = default);

    // Generates structural child points
    Task<List<BulletPoint>> ExtractBulletPointsAsync(string cleanText, Guid transcriptId,
        CancellationToken ct = default);
}
