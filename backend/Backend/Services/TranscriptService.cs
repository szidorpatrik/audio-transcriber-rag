using Backend.Client.DTOs;
using Backend.Data;
using Backend.DTOs;
using Backend.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public sealed class TranscriptService(AppDbContext db, ITranscriptQueue queue) : ITranscriptService
{
    public async Task<TranscriptResponse> CreateTranscriptAsync(TranscriptCreateRequest request,
        CancellationToken ct = default)
    {
        // TODO: save File to disk,
        // TODO: create a background runner with List of pending transcript ids, to process,
        // TODO: client should poll the transcript's status or websocket?,
        // TODO: create a process to run ffmpeg,
        // TODO: convert with ffmpeg,
        // TODO: chop it to pieces with ffmpeg,
        // TODO: feed each piece to whisper,
        // TODO: join the pieces together,
        // TODO: clean transcript with LLM,
        // TODO: create description with LLM,
        // TODO: create summary with LLM,
        // TODO: create bullet points with LLM

        // 1. Uploads folder
        var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
        if (!Directory.Exists(uploadDir))
        {
            Directory.CreateDirectory(uploadDir);
        }

        // 2. Secure filename
        var uniqueId = Guid.NewGuid().ToString();
        var extension = Path.GetExtension(request.File.FileName);
        var secureFileName = $"{uniqueId}{extension}";
        var destinationPath = Path.Combine(uploadDir, secureFileName);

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
}
