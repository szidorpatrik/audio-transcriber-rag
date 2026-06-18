using Backend.Client.Models;
using Pgvector;

namespace Backend.Services;

public interface ILlmEngine
{
    Task<string> CleanTranscriptAsync(string rawText, CancellationToken ct = default);
    Task<string> GenerateSummaryAsync(string cleanText, CancellationToken ct = default);
    Task<string> GenerateDescriptionAsync(string cleanText, CancellationToken ct = default);

    List<TranscriptChunk> CreateSemanticChunks(Guid transcriptId, string cleanedText,
        int wordsPerChunk = 300, int overlapWords = 50);

    Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken ct = default);

    // Generates structural child points
    Task<List<BulletPoint>> ExtractBulletPointsAsync(string cleanText, Guid transcriptId,
        CancellationToken ct = default);
    
    Task<string> SendChatRequestAsync(string systemPrompt, string userPrompt, CancellationToken ct = default);
}
