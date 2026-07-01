using System.Diagnostics;
using System.Text;

namespace Backend.Services;

public interface IMediaProcessor
{
    /// <summary>
    /// Converts input video/audio formats to an optimized format (mono 16kHz WAV for Whisper) 
    /// and splits them into smaller chunks if necessary.
    /// </summary>
    Task<List<string>> PrepareAndChunkMediaAsync(string inputPath, CancellationToken ct = default);
}

public sealed class MediaProcessor : IMediaProcessor
{
    public async Task<List<string>> PrepareAndChunkMediaAsync(string inputPath, CancellationToken ct = default)
    {
        var baseDir = Path.GetDirectoryName(inputPath) ?? Directory.GetCurrentDirectory();
        var runId = Guid.NewGuid().ToString();
        var chunkDir = Path.Combine(baseDir, $"chunks_{runId}");

        if (!Directory.Exists(chunkDir))
        {
            Directory.CreateDirectory(chunkDir);
        }

        try
        {
            var chunkPattern = Path.Combine(chunkDir, "chunk_%04d.wav");

            var ffmpegArgs = $"-hide_banner -loglevel error -i \"{inputPath}\" " +
                             $"-af \"highpass=f=80,loudnorm\" " +
                             $"-ac 1 -ar 16000 -f segment -segment_time 600 \"{chunkPattern}\"";

            var result = await RunProcessAsync("ffmpeg", ffmpegArgs, ct);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg processing segmentation pipeline failed with exit code {result.ExitCode}. Error: {result.Error}");
            }

            // Gather generated chunk streams and sort them chronologically
            var chunks = Directory.GetFiles(chunkDir, "chunk_*.wav")
                .Order()
                .ToList();

            return chunks;
        }
        catch
        {
            // Clean up the workspace folder if processing faults mid-execution
            if (Directory.Exists(chunkDir))
            {
                Directory.Delete(chunkDir, true);
            }

            throw;
        }
    }

    /// <summary>
    /// Thread-safe async execution wrapper handling CLI processes.
    /// </summary>
    private static async Task<(int ExitCode, string Output, string Error)> RunProcessAsync(string command,
        string arguments, CancellationToken ct)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) outputBuilder.AppendLine(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) errorBuilder.AppendLine(e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, outputBuilder.ToString(), errorBuilder.ToString());
    }
}
