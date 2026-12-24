using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// ═══════════════════════════════════════════════════════════════════════════
//  ProfilingDemo.Benchmarks — the code from the "Benchmarks" slide.
//
//  The profiler tells you WHERE time goes in a whole app.
//  BenchmarkDotNet tells you HOW FAST one method is, precisely.
//
//  RUN IT (from this folder, in a terminal):
//      dotnet run -c Release
//
//  It takes a minute or two: BenchmarkDotNet warms up, runs many iterations
//  and does the statistics for you. Results also land in
//  BenchmarkDotNet.Artifacts/results/ (markdown, csv and html).
//
//  Try it in Debug (dotnet run -c Debug): BenchmarkDotNet refuses, because
//  non-optimized numbers would be misleading.
// ═══════════════════════════════════════════════════════════════════════════

BenchmarkRunner.Run<ReportBenchmarks>();

[MemoryDiagnoser]                 // also measure allocations
public class ReportBenchmarks
{
    [Params(1_000, 10_000)]
    public int Rows;

    [Benchmark(Baseline = true)]
    public string Concat()       // V1: string +=
    {
        string report = "";
        for (int i = 0; i < Rows; i++)
            report += "Row " + i + ": value=" + (i * 2) + "\n";
        return report;
    }

    [Benchmark]
    public string Builder()      // V2: StringBuilder
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Rows; i++)
            sb.Append("Row ").Append(i).Append(": value=").Append(i * 2).Append('\n');
        return sb.ToString();
    }
}
