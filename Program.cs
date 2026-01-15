using Scalar.AspNetCore;
using AudioProcessor.Config;
using AudioProcessor.UseCases;

// Load .env file if present
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.SetupPostgres();
builder.SetupFileStore();

builder.Services.AddScoped<SaveAudioFile>();
builder.Services.AddScoped<UploadAudioFile>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/openapi",
        options => { options.WithTitle("Audio Processor API").WithTheme(ScalarTheme.DeepSpace); });
}

app.UseAuthorization();

app.MapControllers();

app.Run();