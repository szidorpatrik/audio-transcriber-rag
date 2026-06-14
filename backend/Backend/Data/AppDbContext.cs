using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Transcript> Transcripts => Set<Transcript>();
    public DbSet<BulletPoint> BulletPoints => Set<BulletPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Transcript>()
            .Property(t => t.Id)
            .HasDefaultValueSql("uuidv7()");

        modelBuilder.Entity<Transcript>()
            .Property(t => t.Status)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<TranscriptStatus>(v, true));

        modelBuilder.Entity<Transcript>()
            .Property(t => t.Language)
            .HasConversion(
                v => v.ToString().ToLowerInvariant(),
                v => Enum.Parse<Language>(v, true)
            );
    }
}