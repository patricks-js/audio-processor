using AudioProcessor.UseCases;
using Xunit;

namespace AudioProcessor.Tests;

public class SummaryTrimmerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TrimToMax_WhenEmpty_ReturnsEmpty(string? input)
    {
        var result = SummaryTrimmer.TrimToMax(input, 50);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TrimToMax_WhenShorterThanLimit_ReturnsTrimmedText()
    {
        var input = "  Short summary  ";

        var result = SummaryTrimmer.TrimToMax(input, 50);

        Assert.Equal("Short summary", result);
    }

    [Fact]
    public void TrimToMax_WhenLongerThanLimit_TruncatesToLimit()
    {
        var input = "1234567890 1234567890 1234567890 1234567890 1234567890";

        var result = SummaryTrimmer.TrimToMax(input, 50);

        Assert.Equal(50, result.Length);
    }
}
