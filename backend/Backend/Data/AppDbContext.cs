using Microsoft.EntityFrameworkCore;
using Models;

namespace Backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Transcript> Transcripts => Set<Transcript>();
    public DbSet<BulletPoint> BulletPoints => Set<BulletPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transcript>()
            .Property(t => t.Status)
            .HasConversion<string>();
    }
}