using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Backend.Services;

public sealed class MediaProcessor : IMediaProcessor
{
    public async Task<List<string>> PrepareAndChunkMediaAsync(string inputPath, CancellationToken ct = default)
    {
        var baseDir = Path.GetDirectoryName(inputPath) ?? Directory.GetCurrentDirectory();
        var runId = Guid.NewGuid().ToString();

        // Establish matching physical file workspaces on disk
        var masterWavPath = Path.Combine(baseDir, $"{runId}_master.wav");
        var chunkDir = Path.Combine(baseDir, $"chunks_{runId}");

        if (!Directory.Exists(chunkDir))
        {
            Directory.CreateDirectory(chunkDir);
        }

        try
        {
            // 1. Convert input audio/video format to optimized mono 16kHz WAV with filters for Whisper
            var convertArgs = $"-hide_banner -loglevel error -i \"{inputPath}\" " +
                              $"-af \"highpass=f=80,loudnorm,silenceremove=start_periods=1:start_silence=0.3:start_threshold=-50dB:stop_periods=-1:stop_duration=0.8:stop_silence=0.3:stop_threshold=-50dB\" " +
                              $"-ac 1 -ar 16000 -f wav \"{masterWavPath}\"";

            var convertResult = await RunProcessAsync("ffmpeg", convertArgs, ct);
            if (convertResult.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg pre-processing failed with exit code {convertResult.ExitCode}. Error: {convertResult.Error}");
            }

            // 2. Compute dynamic split timestamps based on silence detection metrics
            var splitTimes = await GetDynamicSplitTimesAsync(masterWavPath, ct);

            // 3. Segment the master audio track into chunks
            var chunkPattern = Path.Combine(chunkDir, "chunk_%04d.wav");
            string segmentArgs;

            if (!string.IsNullOrWhiteSpace(splitTimes))
            {
                segmentArgs =
                    $"-hide_banner -loglevel error -i \"{masterWavPath}\" -f segment -segment_times {splitTimes} -c copy \"{chunkPattern}\"";
            }
            else
            {
                segmentArgs =
                    $"-hide_banner -loglevel error -i \"{masterWavPath}\" -f segment -segment_time 30 -c copy \"{chunkPattern}\"";
            }

            var segmentResult = await RunProcessAsync("ffmpeg", segmentArgs, ct);
            if (segmentResult.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg chunk segmentation failed with exit code {segmentResult.ExitCode}. Error: {segmentResult.Error}");
            }

            // 4. Gather generated chunk streams, sort chronologically, and return tracking paths
            var chunks = Directory.GetFiles(chunkDir, "chunk_*.wav")
                .Order()
                .ToList();

            return chunks;
        }
        catch
        {
            // Clean up workspace folder if processing faults mid-execution before handoff
            if (Directory.Exists(chunkDir))
            {
                Directory.Delete(chunkDir, true);
            }

            throw;
        }
        finally
        {
            // Always delete the temporary master WAV
            if (File.Exists(masterWavPath))
            {
                File.Delete(masterWavPath);
            }
        }
    }

    /// <summary>
    /// Analyzes the audio stream for quiet points to avoid splicing mid-sentence.
    /// </summary>
    private async Task<string> GetDynamicSplitTimesAsync(string masterPath, CancellationToken ct)
    {
        var targetChunkSize = 30.0;
        var maxChunkSize = 40.0;

        var args = $"-hide_banner -i \"{masterPath}\" -af silencedetect=noise=-45dB:d=0.3 -f null -";
        var result = await RunProcessAsync("ffmpeg", args, ct);

        // FFmpeg logs filter results directly out onto the stderr stream channel
        var output = result.Error;

        var startMatches = Regex.Matches(output, @"silence_start:\s+(\d+\.?\d*)");
        var endMatches = Regex.Matches(output, @"silence_end:\s+(\d+\.?\d*)");

        if (startMatches.Count == 0 || startMatches.Count != endMatches.Count)
        {
            return string.Empty;
        }

        var silenceMidpoints = new List<double>();
        for (var i = 0; i < startMatches.Count; i++)
        {
            // Parse using InvariantCulture to protect dot notation mapping independently of server localization locale setups
            if (double.TryParse(startMatches[i].Groups[1].Value, CultureInfo.InvariantCulture, out var start) &&
                double.TryParse(endMatches[i].Groups[1].Value, CultureInfo.InvariantCulture, out var end))
            {
                silenceMidpoints.Add((start + end) / 2.0);
            }
        }

        var splitTimes = new List<string>();
        var lastSplit = 0.0;

        foreach (var midpoint in silenceMidpoints)
        {
            var currentChunkLen = midpoint - lastSplit;

            if (currentChunkLen >= (targetChunkSize - 5.0) && currentChunkLen <= maxChunkSize)
            {
                splitTimes.Add(midpoint.ToString("F2", CultureInfo.InvariantCulture));
                lastSplit = midpoint;
            }
            else if (currentChunkLen > maxChunkSize)
            {
                var forcedSplit = lastSplit + targetChunkSize;
                splitTimes.Add(forcedSplit.ToString("F2", CultureInfo.InvariantCulture));
                lastSplit = forcedSplit;
            }
        }

        return string.Join(",", splitTimes);
    }

    /// <summary>
    /// Thread-safe async execution wrapper handling CLI processes with built-in task termination tracking constraints.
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

        process.OutputDataReceived += (s, e) =>
        {
            if (e.Data != null) outputBuilder.AppendLine(e.Data);
        };
        process.ErrorDataReceived += (s, e) =>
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
            // Hard-killing child trees upon cancellations
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, outputBuilder.ToString(), errorBuilder.ToString());
    }
}
