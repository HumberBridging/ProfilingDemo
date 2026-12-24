using System.Diagnostics;
using ProfilingDemo;

// ═══════════════════════════════════════════════════════════════════════════
//  ProfilingDemo — SDBP 022 : Performance Profiling & Optimizations
//  ---------------------------------------------------------------------------
//  Two scenarios in one project:
//    • Scenario.Cpu     — prime counting        (profile with CPU Usage)
//    • Scenario.Memory  — report building        (profile with Memory Usage)
//    • Scenario.MemoryCompare — V1, a 2-second pause, then V2 in ONE run, so
//                       the Memory Usage graph shows both side by side
//
//  HOW TO USE THIS DEMO (see README.md for the full walkthrough):
//
//    1. OBSERVE   Read CpuDemo.cs / MemoryDemo.cs. Which version looks costly?
//    2. PROFILE   Build in RELEASE, then Debug > Performance Profiler.
//                 Pick CPU Usage (Cpu) or Memory Usage (Memory). Run it.
//    3. REVISE    Flip UseOptimized below from false to true.
//    4. RE-RUN    Profile again. Compare hot path / allocations / timings.
//
//  Everything you tune lives in the CONFIG block below. No menus or key
//  presses — that keeps profiler runs clean and repeatable.
// ═══════════════════════════════════════════════════════════════════════════

// ── CONFIG : change these, then re-run ─────────────────────────────────────

// Which scenario to run this time.
//   Scenario.Cpu    -> counts primes    (profile with: CPU Usage)
//   Scenario.Memory -> builds a report  (profile with: Memory Usage)
//   Scenario.MemoryCompare -> V1, pause, V2 in one run (Memory Usage graph)
Scenario Run = Scenario.Cpu;

// false = Version 1 (slow / wasteful)   <-- profile this first
// true  = Version 2 (optimized)         <-- flip to this in the REVISE step
bool UseOptimized = true;

// --- CPU scenario knobs (used when Run == Scenario.Cpu) ---
const int UpperBound = 200_000;   // count primes below this — bigger = more CPU
const int CpuIterations = 3;      // repeat the job N times

// --- Memory scenario knobs (used when Run == Scenario.Memory) ---
const int RowCount = 20_000;      // rows in the report — bigger = more allocations
const int MemoryIterations = 3;   // repeat the job N times

// ───────────────────────────────────────────────────────────────────────────

string versionName = Run == Scenario.MemoryCompare
    ? "V1 then V2 (compare)"
    : UseOptimized ? "V2 (optimized)" : "V1 (naive)";

Console.WriteLine("=== ProfilingDemo — SDBP 022 ===");
Console.WriteLine($"Scenario   : {Run}");
Console.WriteLine($"Version    : {versionName}");
Console.WriteLine($"Config     : {BuildConfiguration()}");

var stopwatch = Stopwatch.StartNew();

switch (Run)
{
    case Scenario.Cpu:
        RunCpu();
        break;

    case Scenario.Memory:
        RunMemory();
        break;

    case Scenario.MemoryCompare:
        RunMemoryCompare();
        break;
}

stopwatch.Stop();

Console.WriteLine();
Console.WriteLine($"Total time            : {stopwatch.ElapsedMilliseconds:N0} ms");
Console.WriteLine();
Console.WriteLine("Tip: the Stopwatch tells you IF it changed.");
Console.WriteLine("     The profiler tells you WHERE the CPU time / memory went.");


// ── CPU scenario ────────────────────────────────────────────────────────────
void RunCpu()
{
    Console.WriteLine($"UpperBound : {UpperBound:N0}");
    Console.WriteLine($"Iterations : {CpuIterations}");
    Console.WriteLine("Running (CPU)...");
    Console.WriteLine();

    int primeCount = 0;
    for (int i = 0; i < CpuIterations; i++)
    {
        primeCount = UseOptimized
            ? CpuDemo.CountPrimesV2(UpperBound)
            : CpuDemo.CountPrimesV1(UpperBound);

        Console.WriteLine($"  iteration {i + 1}/{CpuIterations} done");
    }

    Console.WriteLine();
    // Correctness gate: both versions must print the SAME count.
    Console.WriteLine($"Primes below {UpperBound:N0} : {primeCount:N0}");
}


// ── Memory scenario ──────────────────────────────────────────────────────────
void RunMemory()
{
    Console.WriteLine($"RowCount   : {RowCount:N0}");
    Console.WriteLine($"Iterations : {MemoryIterations}");
    Console.WriteLine("Running (Memory)...");
    Console.WriteLine();

    // How many bytes THIS process has allocated in total. Watch this jump
    // for V1 and stay small for V2 — a quick preview of what the profiler's
    // allocation view shows in detail.
    long before = GC.GetTotalAllocatedBytes();

    string report = "";
    for (int i = 0; i < MemoryIterations; i++)
    {
        report = UseOptimized
            ? MemoryDemo.BuildReportV2(RowCount)
            : MemoryDemo.BuildReportV1(RowCount);

        Console.WriteLine($"  iteration {i + 1}/{MemoryIterations} done");
    }

    long allocated = GC.GetTotalAllocatedBytes() - before;

    Console.WriteLine();
    // Correctness gate: both versions must produce the SAME text length.
    Console.WriteLine($"Report length         : {report.Length:N0} chars");
    Console.WriteLine($"Bytes allocated       : {allocated:N0} bytes ({allocated / 1_048_576.0:N1} MB)");
    Console.WriteLine($"GC collections (gen0) : {GC.CollectionCount(0)}");
}


// ── Memory compare scenario ─────────────────────────────────────────────────
// Runs V1, pauses, then runs V2 in ONE process. In the Memory Usage graph you
// see a tall, spiky V1 section, a flat gap, then a small V2 section.
void RunMemoryCompare()
{
    Console.WriteLine($"RowCount   : {RowCount:N0}");
    Console.WriteLine($"Iterations : {MemoryIterations} per version");
    Console.WriteLine();

    var v1 = Measure("V1 string +=", () => MemoryDemo.BuildReportV1(RowCount));

    Console.WriteLine("  pausing 2 s so the two sections are easy to tell apart in the graph...");
    Thread.Sleep(2000);

    var v2 = Measure("V2 StringBuilder", () => MemoryDemo.BuildReportV2(RowCount));

    Console.WriteLine();
    Console.WriteLine($"{"Version",-18} {"Time (ms)",10} {"Allocated (MB)",15} {"Gen0 GCs",9} {"Length",11}");
    foreach (var r in new[] { v1, v2 })
        Console.WriteLine($"{r.Name,-18} {r.Ms,10:N0} {r.Bytes / 1_048_576.0,15:N1} {r.Gen0,9:N0} {r.Length,11:N0}");

    Console.WriteLine();
    Console.WriteLine(v1.Length == v2.Length
        ? "Correctness gate: same report length. Good."
        : "Correctness gate FAILED: the reports differ!");
}

MeasureResult Measure(string name, Func<string> job)
{
    Console.WriteLine($"Running {name}...");
    long bytesBefore = GC.GetTotalAllocatedBytes();
    int gen0Before = GC.CollectionCount(0);
    var sw = Stopwatch.StartNew();

    string report = "";
    for (int i = 0; i < MemoryIterations; i++)
        report = job();

    sw.Stop();
    return new MeasureResult(name, sw.ElapsedMilliseconds,
        GC.GetTotalAllocatedBytes() - bytesBefore,
        GC.CollectionCount(0) - gen0Before,
        report.Length);
}


// Reports whether this build was compiled with optimizations on.
// Reminder: profile in Release for realistic numbers.
static string BuildConfiguration()
{
#if DEBUG
    return "DEBUG  (⚠ switch to Release before profiling)";
#else
    return "RELEASE (good for profiling)";
#endif
}


// Scenario selector used by the CONFIG block above.
enum Scenario
{
    Cpu,
    Memory,
    MemoryCompare
}

// One row of the compare table.
record MeasureResult(string Name, long Ms, long Bytes, int Gen0, int Length);
