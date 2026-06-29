using System.Text;
using Backend.Client.Models;
using Backend.Data;

namespace Backend.Services;

public sealed class TranscriptProcessingWorker(
    ITranscriptQueue queue,
    IServiceProvider serviceProvider,
    ILogger<TranscriptProcessingWorker> logger,
    AppEnvironment env) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Transcript Processing Worker initialized successfully.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var transcriptId = Guid.Empty;

            try
            {
                // 1. Await a notification message from the queue channel
                transcriptId = await queue.DequeueAsync(stoppingToken);
                logger.LogInformation("Picked up transcript job validation reference: {Id}", transcriptId);

                // 2. Open an isolated execution scope container loop
                using var scope = serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var mediaProcessor = scope.ServiceProvider.GetRequiredService<IMediaProcessor>();
                var whisperEngine = scope.ServiceProvider.GetRequiredService<IWhisperEngine>();
                var llmEngine = scope.ServiceProvider.GetRequiredService<ILlmEngine>();

                // 3. Locate record row inside PostgreSQL cluster
                var transcript = await db.Transcripts.FindAsync([transcriptId], cancellationToken: stoppingToken);
                if (transcript is null || transcript.DeletedAt is not null)
                {
                    logger.LogWarning(
                        "Job targets non-existent or deleted transcript identity context. Skipping loop block.");
                    continue;
                }

                // 4. Set processing state flags
                transcript.Status = TranscriptStatus.Processing;
                transcript.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(stoppingToken);

                // Resolve target upload paths configuration
                var physicalPath = Path.Combine(env.UploadsDirPath, transcript.FileName);

                // 5. Multi-Stage Pipeline Execution Loop
                // Stage A: Run FFmpeg to extract audio, normalize downmix channels, and chunk files
                var audioChunks = await mediaProcessor.PrepareAndChunkMediaAsync(physicalPath, stoppingToken);

                // Stage B: Process individual chunks sequentially through the Whisper inference container
                var rawTranscriptionTextBuilder = new StringBuilder();
                foreach (var chunkPath in audioChunks)
                {
                    var chunkText =
                        await whisperEngine.TranscribeChunkAsync(chunkPath, transcript.Language, stoppingToken);
                    rawTranscriptionTextBuilder.Append(chunkText).Append(' ');

                    // Delete the temporary chunk file to prevent disk storage bloat
                    if (File.Exists(chunkPath)) File.Delete(chunkPath);
                }

                var contentRaw = rawTranscriptionTextBuilder.ToString().Trim();
                transcript.ContentRaw = contentRaw;

                // Stage C: Feed raw corpus metadata blocks into LLM context engines for logical refinement
                transcript.Content = await llmEngine.CleanTranscriptAsync(contentRaw, stoppingToken);

                // Create semantic chunks
                var chunks = llmEngine.CreateSemanticChunks(transcript.Id, transcript.Content);

                foreach (var ch in chunks)
                {
                    ch.Embedding = await llmEngine.GenerateEmbeddingAsync(ch.Content, stoppingToken);
                }

                db.TranscriptChunks.AddRange(chunks);

                transcript.Summary =
                    await llmEngine.GenerateSummaryAsync(transcript.Content, stoppingToken);
                transcript.Description =
                    await llmEngine.GenerateDescriptionAsync(transcript.Content, stoppingToken);

                // Stage D: Extract core learning objective records
                var bulletPoints =
                    await llmEngine.ExtractBulletPointsAsync(transcript.Content, transcript.Id, 
                        stoppingToken);

                // Track children
                foreach (var bulletPoint in bulletPoints)
                {
                    db.BulletPoints.Add(bulletPoint);
                }

                // 6. Complete Transaction Lifecycle
                transcript.Status = TranscriptStatus.Completed;
                transcript.UpdatedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Job finished processing successfully. Updated state: {Id}", transcriptId);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Processing Worker shutting down gracefully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Critical fault exception thrown during context parsing loop for identity: {Id}",
                    transcriptId);

                if (transcriptId != Guid.Empty)
                {
                    try
                    {
                        using var backupScope = serviceProvider.CreateScope();
                        var fallbackDb = backupScope.ServiceProvider.GetRequiredService<AppDbContext>();
                        var failedTranscript =
                            await fallbackDb.Transcripts.FindAsync([transcriptId], cancellationToken: stoppingToken);

                        if (failedTranscript is not null)
                        {
                            failedTranscript.Status = TranscriptStatus.Failed;
                            failedTranscript.UpdatedAt = DateTime.UtcNow;
                            await fallbackDb.SaveChangesAsync(stoppingToken);
                        }
                    }
                    catch (Exception fatalEx)
                    {
                        logger.LogCritical(fatalEx, "Unable to write fallback error status flag to database.");
                    }
                }
            }
        }
    }
}
