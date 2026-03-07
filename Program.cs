using Scalar.AspNetCore;
using AudioProcessor.Config;
using AudioProcessor.Endpoints;
using AudioProcessor.Gateways.AudioCompress;
using AudioProcessor.Gateways.AudioFilter;
using AudioProcessor.UseCases;

// Load .env file if present
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.SetupPostgres();
builder.SetupFileStore();
builder.SetupAssemblyAi();

builder.Services.AddScoped<SaveAudioFile>();
builder.Services.AddScoped<UploadAudioFile>();
builder.Services.AddScoped<AudioCompressService>();
builder.Services.AddScoped<AudioFilterService>();
builder.Services.AddScoped<ExtractAudioSummary>();
builder.Services.AddSingleton<AudioJobStore>();

builder.Services.AddSingleton<IBackgroundJobQueue, BackgroundJobQueue>();
builder.Services.AddHostedService<AudioProcessingWorker>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/openapi",
        options => { options.WithTitle("Audio Processor API").WithTheme(ScalarTheme.DeepSpace); });
}

app.UseCors();

app.AudioProcessorEnpoints();

app.Run();
