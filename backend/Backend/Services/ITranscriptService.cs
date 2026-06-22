using Backend.Client.DTOs;
using Backend.DTOs;

namespace Backend.Services;

public interface ITranscriptService
{
    Task<TranscriptResponse> CreateTranscriptAsync(
        TranscriptCreateRequest request,
        CancellationToken ct = default);

    Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(
        CancellationToken ct = default);

    Task<TranscriptResponse?> GetTranscriptByIdAsync(
        Guid id,
        CancellationToken ct = default);

    Task<TranscriptResponse?> UpdateTranscriptAsync(
        Guid id,
        TranscriptUpdateRequest request,
        CancellationToken ct = default);

    Task<bool> DeleteTranscriptAsync(
        Guid id,
        CancellationToken ct = default);

    Task<ChatResponse> ChatTranscriptAsync(
        Guid id,
        ChatRequest request,
        ILlmEngine llmEngine,
        CancellationToken ct);

    Task<bool> TranscriptFileExistsAsync(
        Guid id,
        CancellationToken ct);

    Task<(Stream Stream, string DownloadName)?> GetTranscriptFileForDownloadAsync(
        Guid id,
        CancellationToken ct);
}
