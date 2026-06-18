using Backend.Client.Models;

namespace Backend.Services;

public interface IWhisperEngine
{
    /// <summary>
    /// Sends an audio file chunk to the Whisper AI container and returns the raw text segment string.
    /// </summary>
    Task<string> TranscribeChunkAsync(string chunkPath, Language language, CancellationToken ct = default);
}
