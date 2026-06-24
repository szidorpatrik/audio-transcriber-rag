namespace Backend;

public sealed class AppEnvironment
{
    public string ConnectionString { get; init; } = string.Empty;
    public string WhisperUrl { get; init; } = string.Empty;
    public string LlmUrl { get; init; } = string.Empty;
    public string EmbeddingUrl { get; init; } = string.Empty;
    public string UploadsDirName { get; init; } = string.Empty;
    public string UploadsDirPath => Path.Combine(Directory.GetCurrentDirectory(), UploadsDirName);
}
