using AudioProcessor.Data;
using AudioProcessor.Gateways.FileStore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AudioProcessor.Tests;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"audio-processor-tests-{Guid.NewGuid()}";

    public TestWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable(
            "DATABASE_URL",
            "Host=localhost;Port=5434;Database=audio_processor_db;Username=docker;Password=docker");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(GetContentRoot());
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IFileStoreService>();

            services.AddSingleton<IFileStoreService, FakeFileStoreService>();
        });
    }

    private static string GetContentRoot()
    {
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
    }
}
