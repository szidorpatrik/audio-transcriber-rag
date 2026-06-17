namespace Backend.Services;

public interface IMediaProcessor
{
    /// <summary>
    /// Converts input video/audio formats to an optimized format (mono 16kHz WAV for Whisper) 
    /// and splits them into smaller chunks if necessary.
    /// </summary>
    Task<List<string>> PrepareAndChunkMediaAsync(string inputPath, CancellationToken ct = default);
}
