using AudioProcessor.Entities;
using Microsoft.EntityFrameworkCore;

namespace AudioProcessor;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AudioFileConfiguration());
    }
}