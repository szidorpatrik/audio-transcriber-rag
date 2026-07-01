using Backend.Client.DTOs;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace Backend.Services;

public interface ITranscriptService
{
    Task<TranscriptResponse> CreateTranscriptAsync(
        TranscriptCreateRequest request,
        CancellationToken ct = default);

    Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(
        CancellationToken ct = default);

    Task<TranscriptResponse?> GetTranscriptByIdAsync(
        Guid id,
        CancellationToken ct = default);

    Task<TranscriptResponse?> UpdateTranscriptAsync(
        Guid id,
        TranscriptUpdateRequest request,
        CancellationToken ct = default);

    Task<bool> DeleteTranscriptAsync(
        Guid id,
        CancellationToken ct = default);

    Task<ChatResponse> ChatTranscriptAsync(
        Guid id,
        ChatRequest request,
        ILlmEngine llmEngine,
        CancellationToken ct);

    Task<bool> TranscriptFileExistsAsync(
        Guid id,
        CancellationToken ct);

    Task<(Stream Stream, string DownloadName)?> GetTranscriptFileForDownloadAsync(
        Guid id,
        CancellationToken ct);
}

public sealed class TranscriptService(AppDbContext db, ITranscriptQueue queue, AppEnvironment env) : ITranscriptService
{
    public async Task<TranscriptResponse> CreateTranscriptAsync(TranscriptCreateRequest request,
        CancellationToken ct = default)
    {
        // 1. Uploads folder
        Directory.CreateDirectory(env.UploadsDirPath);

        // 2. Secure filename
        var uniqueId = Guid.NewGuid().ToString();
        var extension = Path.GetExtension(request.File.FileName);
        var secureFileName = $"{uniqueId}{extension}";
        var destinationPath = Path.Combine(env.UploadsDirPath, secureFileName);

        // 3. Copy file to uploads folder via stream
        await using (var stream = new FileStream(destinationPath, FileMode.Create))
        {
            await request.File.CopyToAsync(stream, ct);
        }

        // 4. Map and save initial transcript record
        var newTranscript = request.ToEntity(secureFileName);

        db.Transcripts.Add(newTranscript);
        await db.SaveChangesAsync(ct);

        // 5. Enqueue new job
        await queue.EnqueueAsync(newTranscript.Id);

        return newTranscript.ToResponse();
    }

    public async Task<IEnumerable<TranscriptItemResponse>> GetAllTranscriptsAsync(CancellationToken ct = default)
    {
        var transcripts = await db.Transcripts
            .AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .ToListAsync(ct);

        return transcripts.Select(t => t.ToItemResponse());
    }

    public async Task<TranscriptResponse?> GetTranscriptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Include(t => t.BulletPoints)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        return transcript?.ToResponse();
    }

    public async Task<TranscriptResponse?> UpdateTranscriptAsync(Guid id, TranscriptUpdateRequest request,
        CancellationToken ct = default)
    {
        var transcript = await db.Transcripts
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        if (transcript is null) return null;

        transcript.Title = request.Title;
        transcript.Language = request.Language;
        transcript.Description = request.Description;
        transcript.Content = request.Content;
        transcript.ContentRaw = request.ContentRaw;
        transcript.Summary = request.Summary;
        transcript.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return transcript.ToResponse();
    }

    public async Task<bool> DeleteTranscriptAsync(Guid id, CancellationToken ct = default)
    {
        var transcript = await db.Transcripts
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);

        if (transcript is null) return false;

        transcript.DeletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ChatResponse> ChatTranscriptAsync(Guid id, ChatRequest request, ILlmEngine llmEngine,
        CancellationToken ct)
    {
        // 1. Verify the transcript exists
        var transcriptExists = await db.Transcripts.AnyAsync(t => t.Id == id && t.DeletedAt == null, ct);
        if (!transcriptExists)
        {
            throw new KeyNotFoundException("Transcript reference context target missing.");
        }

        // 2. Compute the 1024-dimensional query embedding via Nomic/Mxbai Python engine
        var queryEmbedding = await llmEngine.GenerateEmbeddingAsync(request.Question, ct);
        if (queryEmbedding is null)
        {
            throw new InvalidOperationException("Failed to calculate semantic space dimensions.");
        }

        // 3. Perform the pgvector Similarity Search using True Cosine Distance matching
        var contextChunks = await db.TranscriptChunks
            .AsNoTracking()
            .Where(c => c.TranscriptId == id && c.Embedding != null)
            .OrderBy(c => c.Embedding!.CosineDistance(queryEmbedding))
            .Take(4)
            .Select(c => c.Content)
            .ToListAsync(ct);

        if (contextChunks.Count == 0)
        {
            return new ChatResponse { Answer = "No matching transcript segments found to answer the question." };
        }

        // 4. Construct the RAG Grounded Context Block
        var contextCorpus = string.Join("\n\n---\n\n", contextChunks);

        // 5. Structure the System Prompt to prevent LLM hallucinations
        const string systemPrompt =
            """
            You are a precise corporate intelligence and learning assistant. Your task is to answer the user's question using ONLY the provided transcript segments.

            CRITICAL INSTRUCTIONS:
            - Rely strictly on the provided transcript facts. Do NOT invent, assume, or extrapolate information.
            - If the question cannot be answered completely using only the text segments provided, state clearly that the transcript does not provide sufficient data to answer.
            - Maintain a factual, clear, and professional corporate tone. Do not mention "the context chunks" or "the database" to the end user—simply answer using the text as your knowledge source.
            """;

        var userPrompt =
            $"""
             [TRANSCRIPT SEGMENTS FOR REFERENCE]
             {contextCorpus}

             [USER QUESTION]
             {request.Question}
             """;

        var answerText = await llmEngine.SendChatRequestAsync(systemPrompt, userPrompt, ct);

        return new ChatResponse { Answer = answerText };
    }

    public async Task<bool> TranscriptFileExistsAsync(
        Guid id,
        CancellationToken ct)
    {
        var fileName = await db.Transcripts
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.FileName)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        return File.Exists(GetFilePath(fileName));
    }

    public async Task<(Stream Stream, string DownloadName)?>
        GetTranscriptFileForDownloadAsync(
            Guid id,
            CancellationToken ct)
    {
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Title,
                x.FileName
            })
            .FirstOrDefaultAsync(ct);

        if (transcript is null)
            return null;

        var path = GetFilePath(transcript.FileName);

        if (!File.Exists(path))
            return null;

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitizedTitle = string.Concat(transcript.Title.Split(invalidChars)).Trim();
        var extension = Path.GetExtension(transcript.FileName);
        var targetDownloadName = $"{sanitizedTitle}{extension}";

        return (
            Stream: File.OpenRead(path),
            DownloadName: targetDownloadName
        );
    }

    private string GetFilePath(string fileName)
        => Path.Combine(env.UploadsDirPath, fileName);
}
