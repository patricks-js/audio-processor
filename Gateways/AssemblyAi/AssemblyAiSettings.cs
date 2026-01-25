namespace AudioProcessor.Gateways.AssemblyAi;

public class AssemblyAiSettings
{
    public const string SectionName = "AssemblyAI";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://api.assemblyai.com";
}
