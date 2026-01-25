using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AudioProcessor.Gateways.AssemblyAi;

public class AssemblyAiClient(
    HttpClient httpClient,
    IOptions<AssemblyAiSettings> settings,
    ILogger<AssemblyAiClient> logger)
{
    private const string SpeechModel = "nano";
    private const string SummaryModel = "informative";
    private const string SummaryType = "headline";
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(3);
    private readonly AssemblyAiSettings _settings = settings.Value;

    public async Task<string> GenerateSummaryAsync(string filePath, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("AssemblyAI base URL: {BaseUrl}", _settings.BaseUrl);
        logger.LogInformation("AssemblyAI API key length: {ApiKeyLength}", _settings.ApiKey?.Length ?? 0);
        var uploadUrl = await UploadFileAsync(filePath, cancellationToken);
        var transcriptId = await CreateTranscriptAsync(uploadUrl, cancellationToken);
        return await PollForSummaryAsync(transcriptId, cancellationToken);
    }

    private async Task<string> UploadFileAsync(string filePath, CancellationToken cancellationToken)
    {
        await using var fileStream = File.OpenRead(filePath);
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        using var response = await httpClient.PostAsync(BuildUri("/v2/upload"), fileContent, cancellationToken);
        if (!response.IsSuccessStatusCode)
            await LogAssemblyAiError(response, "upload");
        response.EnsureSuccessStatusCode();

        using var jsonDoc =
            await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
        var uploadUrl = jsonDoc?.RootElement.GetProperty("upload_url").GetString();

        return string.IsNullOrWhiteSpace(uploadUrl)
            ? throw new InvalidOperationException("Failed to get upload URL from AssemblyAI response.")
            : uploadUrl;
    }

    private async Task<string> CreateTranscriptAsync(string audioUrl, CancellationToken cancellationToken)
    {
        var requestData = new
        {
            audio_url = audioUrl,
            speech_model = SpeechModel,
            summarization = true,
            summary_model = SummaryModel,
            summary_type = SummaryType
        };

        using var response =
            await httpClient.PostAsJsonAsync(BuildUri("/v2/transcript"), requestData, cancellationToken);
        if (!response.IsSuccessStatusCode)
            await LogAssemblyAiError(response, "transcript");
        response.EnsureSuccessStatusCode();

        using var jsonDoc =
            await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
        var transcriptId = jsonDoc?.RootElement.GetProperty("id").GetString();

        return string.IsNullOrWhiteSpace(transcriptId)
            ? throw new InvalidOperationException("Failed to get transcript ID from AssemblyAI response.")
            : transcriptId;
    }

    private async Task<string> PollForSummaryAsync(string transcriptId, CancellationToken cancellationToken)
    {
        while (true)
        {
            using var response =
                await httpClient.GetAsync(BuildUri($"/v2/transcript/{transcriptId}"), cancellationToken);
            if (!response.IsSuccessStatusCode)
                await LogAssemblyAiError(response, "polling");
            response.EnsureSuccessStatusCode();

            using var jsonDoc =
                await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
            if (jsonDoc is null)
                throw new InvalidOperationException("Failed to read AssemblyAI transcript response.");

            var root = jsonDoc.RootElement;
            var status = root.GetProperty("status").GetString();

            switch (status)
            {
                case "completed":
                {
                    if (root.TryGetProperty("summary", out var summaryElement))
                        return summaryElement.GetString() ?? string.Empty;

                    if (root.TryGetProperty("text", out var textElement))
                        return textElement.GetString() ?? string.Empty;

                    return string.Empty;
                }
                case "error":
                {
                    var errorMessage = root.TryGetProperty("error", out var errorElement)
                        ? errorElement.GetString() ?? "Unknown error"
                        : "Unknown error";
                    throw new InvalidOperationException($"AssemblyAI transcription failed: {errorMessage}");
                }
                default:
                    await Task.Delay(PollingInterval, cancellationToken);
                    break;
            }
        }
    }

    private Uri BuildUri(string relativePath)
    {
        var baseUrl = _settings.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = "https://api.assemblyai.com";

        if (!baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = $"https://{baseUrl}";
        }

        return new Uri(new Uri(baseUrl), relativePath);
    }

    private async Task LogAssemblyAiError(HttpResponseMessage response, string operation)
    {
        var body = await response.Content.ReadAsStringAsync();
        var trimmedBody = body.Length > 500 ? $"{body[..500]}..." : body;

        logger.LogWarning(
            "AssemblyAI {Operation} failed: {StatusCode} {Reason}. Body: {Body}",
            operation,
            (int)response.StatusCode,
            response.ReasonPhrase,
            trimmedBody);
    }
}
