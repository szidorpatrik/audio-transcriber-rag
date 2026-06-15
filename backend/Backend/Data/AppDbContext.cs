using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transcript> Transcripts => Set<Transcript>();
    public DbSet<BulletPoint> BulletPoints => Set<BulletPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Transcript
        var transcript = modelBuilder.Entity<Transcript>();

        transcript.Property(t => t.Id)
            .HasDefaultValueSql("uuidv7()");

        transcript.Property(t => t.Status)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<TranscriptStatus>(v, true));

        transcript.Property(t => t.Language)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<Language>(v, true)
            );

        // Constraints
        transcript.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        transcript
            .Property(t => t.Language)
            .HasConversion<string>()
            .HasMaxLength(20);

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
    }
}
