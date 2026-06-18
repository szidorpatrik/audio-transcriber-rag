using Backend.Client.Models;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace Backend.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transcript> Transcripts => Set<Transcript>();
    public DbSet<BulletPoint> BulletPoints => Set<BulletPoint>();
    public DbSet<TranscriptChunk> TranscriptChunks => Set<TranscriptChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // DB Extension
        modelBuilder.HasPostgresExtension("vector");

        // Transcript
        var transcript = modelBuilder.Entity<Transcript>();

        transcript.Property(t => t.Id)
            .HasDefaultValueSql("uuidv7()");

        transcript.HasMany(t => t.Chunks)
            .WithOne(c => c.Transcript)
            .HasForeignKey(c => c.TranscriptId);

        // Enum conversion
        transcript.Property(t => t.Status)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<TranscriptStatus>(v, true))
            .HasMaxLength(30)
            .IsRequired();

        transcript.Property(t => t.Language)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<Language>(v, true))
            .HasMaxLength(20)
            .IsRequired();

        // Text Length Constraints
        transcript.Property(t => t.Title)
            .HasMaxLength(Transcript.MaxTitleLength)
            .IsRequired();

        transcript.Property(t => t.FileName)
            .HasMaxLength(Transcript.MaxFileNameLength)
            .IsRequired();

        transcript.Property(t => t.Description)
            .HasMaxLength(Transcript.MaxDescriptionLength);

        transcript.Property(t => t.Content)
            .HasMaxLength(Transcript.MaxContentLength);

        transcript.Property(t => t.ContentRaw)
            .HasMaxLength(Transcript.MaxContentLength);

        transcript.Property(t => t.Summary)
            .HasMaxLength(Transcript.MaxSummaryLength);

        // Bulletpoint
        var bulletpoint = modelBuilder.Entity<BulletPoint>();

        bulletpoint.Property(t => t.Id)
            .HasDefaultValueSql("uuidv7()");

        bulletpoint.Property(b => b.Title)
            .HasMaxLength(BulletPoint.MaxTitleLength)
            .IsRequired();

        bulletpoint.Property(t => t.Content)
            .HasMaxLength(BulletPoint.MaxContentLength)
            .IsRequired();

        // Chunks
        var chunk = modelBuilder.Entity<TranscriptChunk>();

        chunk.Property(c => c.Id)
            .HasDefaultValueSql("uuidv7()");

        chunk.Property(c => c.Content)
            .HasMaxLength(TranscriptChunk.MaxContentLength)
            .IsRequired();

        chunk.Property(c => c.Embedding)
            .HasColumnType("vector(1024)")
            .IsRequired(false);

        chunk.HasOne(c => c.Transcript)
            .WithMany(t => t.Chunks)
            .HasForeignKey(c => c.TranscriptId)
            .OnDelete(DeleteBehavior.Cascade);

        chunk.HasIndex(c => c.TranscriptId);
        chunk.HasIndex(c => new { c.TranscriptId, c.ChunkIndex });
    }
}
