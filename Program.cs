using Scalar.AspNetCore;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using AudioProcessor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

// Load .env file if present
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Db Credentials
var connectionString = builder.Configuration.GetConnectionString("MyAppCs");

// Configure R2 Settings
builder.Services.Configure<R2Settings>(options =>
{
    // Bind from "R2" section
    builder.Configuration.GetSection(R2Settings.SectionName).Bind(options);

    // Override with flat env vars if present
    var accessKey = builder.Configuration["R2_ACCESS_KEY"];
    if (!string.IsNullOrEmpty(accessKey)) options.AccessKey = accessKey;

    var secretKey = builder.Configuration["R2_SECRET_KEY"];
    if (!string.IsNullOrEmpty(secretKey)) options.SecretKey = secretKey;

    var accountId = builder.Configuration["R2_ACCOUNT_ID"];
    if (!string.IsNullOrEmpty(accountId)) options.AccountId = accountId;

    var bucketName = builder.Configuration["R2_BUCKET_NAME"];
    if (!string.IsNullOrEmpty(bucketName)) options.BucketName = bucketName;
    
    var publicUrl = builder.Configuration["R2_PUBLIC_URL"];
    if (!string.IsNullOrEmpty(publicUrl)) options.PublicUrl = publicUrl;
});

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<R2StorageService>();
builder.Services.AddScoped<AudioFileService>();

builder.Services.AddSingleton<IAmazonS3>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<R2Settings>>().Value;

    if (string.IsNullOrWhiteSpace(settings.BucketName) ||
        string.IsNullOrWhiteSpace(settings.AccessKey) ||
        string.IsNullOrWhiteSpace(settings.SecretKey) ||
        string.IsNullOrWhiteSpace(settings.AccountId))
    {
        throw new InvalidOperationException("Missing R2 configuration. Please ensure R2_BUCKET_NAME, R2_ACCESS_KEY, R2_SECRET_KEY, and R2_ACCOUNT_ID are set in .env or appsettings.json.");
    }
    
    var credentials = new BasicAWSCredentials(settings.AccessKey, settings.SecretKey);
    var config = new AmazonS3Config
    {
        ServiceURL = $"https://{settings.AccountId}.r2.cloudflarestorage.com",
    };

    return new AmazonS3Client(credentials, config);
});

builder.Services.AddHealthChecks()
    .AddCheck<R2HealthCheck>("r2");

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/openapi", options =>
    {
        options.WithTitle("Audio Processor API").WithTheme(ScalarTheme.DeepSpace);
    });
}

app.UseAuthorization();

app.MapHealthChecks("/health", new()
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        };

        await context.Response.WriteAsJsonAsync(response);
    }
});

app.MapControllers();

app.Run();