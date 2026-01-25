using AudioProcessor.Gateways.AssemblyAi;
using Microsoft.Extensions.Options;

namespace AudioProcessor.Config;

public static class AssemblyAiConfig
{
    public static void SetupAssemblyAi(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<AssemblyAiSettings>(options =>
        {
            builder.Configuration.GetSection(AssemblyAiSettings.SectionName).Bind(options);

            var apiKey = builder.Configuration["ASSEMBLYAI_API_KEY"];
            if (!string.IsNullOrWhiteSpace(apiKey)) options.ApiKey = apiKey;

            var baseUrl = builder.Configuration["ASSEMBLYAI_BASE_URL"];
            if (!string.IsNullOrWhiteSpace(baseUrl)) options.BaseUrl = baseUrl;

            if (string.IsNullOrWhiteSpace(options.BaseUrl))
                options.BaseUrl = "https://api.assemblyai.com";
        });

        builder.Services.AddHttpClient<AssemblyAiClient>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<AssemblyAiSettings>>().Value;
            if (string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                throw new InvalidOperationException(
                    "Missing AssemblyAI configuration. Please ensure ASSEMBLYAI_API_KEY is set in .env or appsettings.json.");
            }

            client.BaseAddress = new Uri(settings.BaseUrl);
            client.DefaultRequestHeaders.Add("authorization", settings.ApiKey);
        });
    }
}
