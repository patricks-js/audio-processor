namespace AudioProcessor.UseCases;

public static class SummaryTrimmer
{
    public static string TrimToMax(string? summary, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(summary))
            return string.Empty;

        var trimmed = summary.Trim();
        if (trimmed.Length <= maxLength)
            return trimmed;

        return trimmed[..maxLength].TrimEnd();
    }
}
