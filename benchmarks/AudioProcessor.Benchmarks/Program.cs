using BenchmarkDotNet.Running;

BenchmarkSwitcher.FromAssembly(typeof(AudioProcessor.Benchmarks.AudioCompressServiceBenchmark).Assembly).Run(args);
