using System.Net.Http.Json;
using Backend.Client.DTOs;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Backend.Client.Services;

public sealed class ClientTranscriptService(HttpClient http, IJSRuntime js) : IClientTranscriptService
{
    public async Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(CancellationToken ct = default)
    {
        var result = await http.GetFromJsonAsync<IEnumerable<TranscriptItemResponse>>("api/v1/transcripts", ct);
        return result ?? [];
    }

    public async Task<TranscriptResponse?> GetTranscriptByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await http.GetFromJsonAsync<TranscriptResponse>($"api/v1/transcripts/{id}", ct);
    }

    public async Task<TranscriptResponse> CreateTranscriptAsync(string title, Models.Language language,
        IBrowserFile file, CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(title), "Title");
        content.Add(new StringContent(((int)language).ToString()), "Language");

        // Open browser stream safely (Supports massive video allocations up to 2GB)
        var fileStream = file.OpenReadStream(maxAllowedSize: 2L * 1024 * 1024 * 1024, cancellationToken: ct);
        var streamContent = new StreamContent(fileStream);
        content.Add(streamContent, "File", file.Name);

        var response = await http.PostAsync("api/v1/transcripts", content, ct);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<TranscriptResponse>(ct);
        return created!;
    }

    public async Task<bool> DeleteTranscriptAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.DeleteAsync($"api/v1/transcripts/{id}", ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<ChatResponse> ChatTranscriptAsync(Guid id, ChatRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync($"api/v1/transcripts/{id}/chat", request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
        return result ?? new ChatResponse { Answer = "An empty payload sequence returned from server." };
    }

    public async Task DownloadTranscriptFileAsync(Guid id, CancellationToken ct = default)
    {
        // Points directly to the specific transcript ID endpoint route
        var downloadUrl = $"api/v1/transcripts/{id}/download";

        // Triggers the browser's download manager to intercept the streamed file and apply the server's filename header
        await js.InvokeVoidAsync("eval", ct, $"""
                                                  const a = document.createElement('a');
                                                  a.href = '{downloadUrl}';
                                                  document.body.appendChild(a);
                                                  a.click();
                                                  document.body.removeChild(a);
                                              """);
    }
}
