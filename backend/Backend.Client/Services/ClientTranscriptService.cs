using System.Net.Http.Json;
using Backend.Client.DTOs;
using Backend.Client.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace Backend.Client.Services;

public interface IClientTranscriptService
{
    Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(CancellationToken ct = default);
    Task<TranscriptResponse?> GetTranscriptByIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> CreateTranscriptAsync(string title, Models.Language language, IBrowserFile file,
        CancellationToken ct = default);

    Task<bool> DeleteTranscriptAsync(Guid id, CancellationToken ct = default);

    Task<ChatResponse> ChatTranscriptAsync(Guid id, ChatRequest request, CancellationToken ct = default);
    Task<bool> DownloadTranscriptFileAsync(Guid id, string title, CancellationToken ct = default);
}

public sealed class ClientTranscriptService(
    HttpClient http,
    NavigationManager nav,
    ISnackbar snackbar) : IClientTranscriptService
{
    public async Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(CancellationToken ct = default)
    {
        var response = await http.GetAsync("api/v1/transcripts", ct);
        if (!response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<IEnumerable<TranscriptItemResponse>>(ct) ?? [];
    }

    public async Task<TranscriptResponse?> GetTranscriptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/v1/transcripts/{id}", ct);
        if (!response.IsSuccessStatusCode) return null;

        return await response.Content.ReadFromJsonAsync<TranscriptResponse>(ct);
    }

    public async Task<bool> CreateTranscriptAsync(
        string title,
        Language language,
        IBrowserFile file,
        CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(title), "Title");
        content.Add(new StringContent(((int)language).ToString()), "Language");

        var fileStream = file.OpenReadStream(maxAllowedSize: 2L * 1024 * 1024 * 1024, cancellationToken: ct);
        var streamContent = new StreamContent(fileStream);
        content.Add(streamContent, "File", file.Name);

        var response = await http.PostAsync("api/v1/transcripts", content, ct);

        if (!response.IsSuccessStatusCode) return false;

        await response.Content.ReadFromJsonAsync<TranscriptResponse>(ct);
        return true;
    }

    public async Task<bool> DeleteTranscriptAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.DeleteAsync($"api/v1/transcripts/{id}", ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<ChatResponse> ChatTranscriptAsync(Guid id, ChatRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync($"api/v1/transcripts/{id}/chat", request, ct);

        if (!response.IsSuccessStatusCode)
            return new ChatResponse { Answer = "Failed to process the request." };

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
        return result ?? new ChatResponse { Answer = "Response was empty." };
    }

    public async Task<bool> DownloadTranscriptFileAsync(
        Guid id,
        string fileName,
        CancellationToken ct = default)
    {
        var response = await http.GetAsync(
            $"api/v1/transcripts/{id}/download",
            HttpCompletionOption.ResponseHeadersRead,
            ct);

        if (!response.IsSuccessStatusCode)
            return false;

        nav.NavigateTo($"api/v1/transcripts/{id}/download", forceLoad: true);
        return true;
    }
}
