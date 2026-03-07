using BenchmarkDotNet.Attributes;
using AudioProcessor.UseCases;

namespace AudioProcessor.Benchmarks;

[MemoryDiagnoser]
public class SummaryTrimmerBenchmark
{
    private const string _shortSummary = "This is a short summary.";
    private const string _longSummary = "This is a very long summary that needs to be truncated to exactly one hundred characters because the api requires it to fit into the database column which is only length 100. This is an extra sentence to make sure it's long enough.";

    [Benchmark]
    public void TrimShortSummary()
    {
        SummaryTrimmer.TrimToMax(_shortSummary, 100);
    }

    [Benchmark]
    public void TrimLongSummary()
    {
        SummaryTrimmer.TrimToMax(_longSummary, 100);
    }

    [Benchmark]
    public void TrimNullSummary()
    {
        SummaryTrimmer.TrimToMax(null, 100);
    }
}