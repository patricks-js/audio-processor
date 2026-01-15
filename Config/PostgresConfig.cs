using AudioProcessor.Data;
using Microsoft.EntityFrameworkCore;

namespace AudioProcessor.Config;

public static class PostgresConfig
{
    public static void SetupPostgres(this WebApplicationBuilder builder)
    {
        var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") ?? 
                               throw new InvalidOperationException("Postgres: host not found.");
        
        builder.Services.AddDbContext<AppDbContext>(options => 
            options.UseNpgsql(connectionString));
    }
}