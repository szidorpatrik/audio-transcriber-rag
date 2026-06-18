using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Backend.Client.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Backend.Services;

public sealed class WhisperEngine : IWhisperEngine
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WhisperEngine> _logger;
    private readonly string _whisperUrl;
    private string _previousText = string.Empty;

    public WhisperEngine(HttpClient httpClient, IConfiguration configuration, ILogger<WhisperEngine> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        // Pull the endpoint base URL from environment variables or application configuration
        _whisperUrl = configuration["WHISPER_URL"] ?? "http://whisper:8080/inference";
    }

    public async Task<string> TranscribeChunkAsync(string chunkPath, Language language, CancellationToken ct = default)
    {
        if (!File.Exists(chunkPath))
        {
            throw new FileNotFoundException("Target chunk audio file path was not found on disk.", chunkPath);
        }

        // 1. Map the C# Language enum directly to the lowercase format strings your container expects
        var langCode = language switch
        {
            Language.Hu => "hu",
            Language.En => "en",
            Language.De => "de",
            Language.Ru => "ru",
            Language.Ja => "ja",
            _ => "auto"
        };

        _logger.LogInformation("Uploading segment chunk {Chunk} to Whisper via lang mode: {Lang}",
            Path.GetFileName(chunkPath), langCode);

        // 2. Replicate the Python prompt logic configuration
        var basePrompt = $"Transcribe accurately in {langCode}. Include slang and swear words.";
        var finalPrompt = basePrompt;

        // Extract the last 80 words of previous text to maintain language consistency
        if (!string.IsNullOrWhiteSpace(_previousText))
        {
            var words = _previousText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var shortContext = string.Join(" ", words.TakeLast(80));
            finalPrompt = $"{basePrompt} Context: {shortContext}";
        }

        // 3. Build multipart form content structure matching the Python request rules
        using var formContent = new MultipartFormDataContent();

        // Map configuration data pairs
        formContent.Add(new StringContent(langCode), "language");
        formContent.Add(new StringContent("5"), "beam_size");
        formContent.Add(new StringContent("5"), "best_of");
        formContent.Add(new StringContent("true"), "condition_on_previous_text");
        formContent.Add(new StringContent("2.0"), "compression_ratio_threshold");
        formContent.Add(new StringContent("-0.5"), "logprob_threshold");
        formContent.Add(new StringContent("0.6"), "no_speech_threshold");
        formContent.Add(new StringContent("0.0"), "temperature");
        formContent.Add(new StringContent(finalPrompt), "prompt");

        // Open file stream content block
        await using var fileStream = new FileStream(chunkPath, FileMode.Open, FileAccess.Read);
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");

        // Add file parameter using explicit name fields
        formContent.Add(streamContent, "file", Path.GetFileName(chunkPath));

        // 4. Send POST request to Whisper API
        // Adjust endpoint routing path if your python microservice targets an alternative subpath (e.g., /transcribe or /asr)
        var response = await _httpClient.PostAsync(_whisperUrl, formContent, ct);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Whisper engine container responded with error code {Code}. Details: {Details}",
                response.StatusCode, errorBody);
            throw new HttpRequestException(
                $"Whisper container processing failed with status code {response.StatusCode}.");
        }

        // 5. Parse JSON payload response layout securely
        var result = await response.Content.ReadFromJsonAsync<WhisperResponse>(cancellationToken: ct);
        var extractedText = result?.Text?.Trim() ?? string.Empty;

        // Accumulate state text inside this Scoped service lifecycle instance
        if (!string.IsNullOrWhiteSpace(extractedText))
        {
            _previousText = string.IsNullOrWhiteSpace(_previousText)
                ? extractedText
                : $"{_previousText} {extractedText}";
        }

        return extractedText;
    }

    /// <summary>
    /// Internal DTO schema representing the default structure returned from the inference server.
    /// </summary>
    private sealed class WhisperResponse
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
