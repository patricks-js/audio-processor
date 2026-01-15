using AudioProcessor.Data.Builder;
using AudioProcessor.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AudioProcessor.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AudioFileBuilder());
    }
}