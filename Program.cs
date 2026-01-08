using Scalar.AspNetCore;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using AudioProcessor;

var builder = WebApplication.CreateBuilder(args);

// S3 Credentials
var r2AccessKey = builder.Configuration["R2_ACCESS_KEY"];
var r2SecretKey = builder.Configuration["R2_SECRET_KEY"];
var r2AccountId = builder.Configuration["R2_ACCOUNT_ID"];

var credentials = new BasicAWSCredentials(r2AccessKey, r2SecretKey);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddScoped<R2StorageService>();
builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var config = new AmazonS3Config
    {
        ServiceURL = $"https://{r2AccountId}.r2.cloudflarestorage.com",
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