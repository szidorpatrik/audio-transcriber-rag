using Backend.Client.DTOs;
using Microsoft.AspNetCore.Components.Forms;

namespace Backend.Client.Services;

public interface IClientTranscriptService
{
    Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(CancellationToken ct = default);
    Task<TranscriptResponse?> GetTranscriptByIdAsync(Guid id, CancellationToken ct = default);

    Task<TranscriptResponse> CreateTranscriptAsync(string title, Models.Language language, IBrowserFile file,
        CancellationToken ct = default);

    Task<bool> DeleteTranscriptAsync(Guid id, CancellationToken ct = default);

    Task<ChatResponse> ChatTranscriptAsync(Guid id, ChatRequest request, CancellationToken ct = default);
    Task<bool> DownloadTranscriptFileAsync(Guid id, string title, CancellationToken ct = default);
}
