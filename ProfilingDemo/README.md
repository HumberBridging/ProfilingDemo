# ProfilingDemo — Student Walkthrough
### SDBP 022 · Performance Profiling & Optimizations

This is a hands-on lab. You'll take small programs that do real work, measure
them with the **Visual Studio Performance Profiler**, find the slow/wasteful
part, fix it, and prove the fix worked with data — not a guess.

There are **three scenarios** in one project, plus a small benchmark project:

- **CPU scenario** — a prime-counting job (profile with **CPU Usage**)
- **Memory scenario** — building a big text report (profile with **Memory Usage**)
- **MemoryCompare scenario** — runs the slow and the fixed report back to back
  in one run, so the Memory Usage graph shows both side by side
- **ProfilingDemo.Benchmarks** — the BenchmarkDotNet code from the slides

Both follow the four steps from the slide:
**Observe → Profile → Revise → Re-run.**

---

## What's in here

| File | What it is |
|------|------------|
| `Program.cs` | The runner. All the knobs you tune live in the `CONFIG` block at the top. |
| `CpuDemo.cs` | CPU workload: `CountPrimesV1` (naive) vs `CountPrimesV2` (optimized). |
| `MemoryDemo.cs` | Memory workload: `BuildReportV1` (`string +=`) vs `BuildReportV2` (`StringBuilder`). |
| `ProfilingDemo.sln` / `.csproj` | The Visual Studio solution (.NET 10). |
| `../ProfilingDemo.Benchmarks/` | BenchmarkDotNet project: `string +=` vs `StringBuilder`, measured precisely. |

Both scenarios are stand-ins for **real jobs**:
- Prime counting ≈ any CPU-bound loop — image processing, encryption/hashing,
  search ranking, a nightly analytics batch.
- Report building ≈ generating a CSV export, HTML/email body, log file, or JSON
  dump — anywhere you assemble text in a loop.

The lesson isn't primes or reports. It's that a small change, made **where the
profiler points**, turns an expensive job into a cheap one.

---

## Before you start

- **.NET 10 SDK**
- **Visual Studio 2026** with the built-in Performance Profiler
- Open `ProfilingDemo.sln` in Visual Studio.

> **Golden rule:** always profile in **Release**, with **no debugger attached**.
> Debug builds turn off optimizations and add overhead, so the numbers lie.
> Switch the toolbar dropdown from `Debug` to `Release` now.

### The one config block you touch

At the top of `Program.cs`:

```csharp
Scenario Run = Scenario.Cpu;   // Cpu, Memory or MemoryCompare
bool UseOptimized = false;     // false = V1 (slow), true = V2 (fixed)

// CPU knobs
const int UpperBound = 200_000;
const int CpuIterations = 3;

// Memory knobs
const int RowCount = 20_000;
const int MemoryIterations = 3;
```

Pick a scenario with `Run`, keep `UseOptimized = false` to start.

> The sizes are picked so V1 runs for a few seconds: long enough to profile,
> short enough for class. If your machine is much faster or slower, change
> `CpuIterations` / `UpperBound` or `RowCount`. Don't go much above 20,000 rows:
> V1's cost grows with the **square** of the rows (double the rows, about 4× the time).

---

# Scenario A — CPU (prime counting)

### Step 1 — OBSERVE
Open `CpuDemo.cs`.
- `CountPrimesV1` → `IsPrimeNaive`: tests **every** divisor from `2` to `n-1`
  (~`n` divisions per number).
- `CountPrimesV2` → `IsPrimeFast`: tests only **odd** divisors up to **√n**
  (~`√n / 2` divisions per number).

Predict which method will dominate the CPU time. Write it down.

### Step 2 — PROFILE
Set `Run = Scenario.Cpu`, `UseOptimized = false`, **Release** build.
`Debug > Performance Profiler` (Alt+F2) → tick **CPU Usage** → **Start**.
Read **Top Functions** and expand the **Hot Path**.

**Expected:** about 99% of CPU time (self) is in `CountPrimesV1`. Where's
`IsPrimeNaive`? In Release the JIT **inlines** that small helper into its caller,
so its time is billed to `CountPrimesV1`. Double-click it and the hot line is the
`number % divisor` check.
That's your bottleneck. Did it match your guess?

### Step 3 — REVISE
Change one line: `const bool UseOptimized = true;`
You're not rewriting the program — just routing through the fixed method.

### Step 4 — RE-RUN
Profile again. The hot path is now `CountPrimesV2` (with `IsPrimeFast` inlined) doing a fraction of the work,
and total time drops sharply.

**Correctness gate:** both versions must print **17,984** primes for
`UpperBound = 200,000`. An "optimization" that changes the answer is a bug.

| | V1 (naive) | V2 (optimized) |
|---|---|---|
| Primes below 200,000 | 17,984 | 17,984 (same — good) |
| Dominant hot-path method | `CountPrimesV1` (IsPrimeNaive inlined) | `CountPrimesV2` (IsPrimeFast inlined) |
| Sample time (3 iterations) | ~9 s | ~25 ms |
| Relative speed | baseline | typically **hundreds of times faster** |

---

# Scenario B — Memory (report building)

### Step 1 — OBSERVE
Open `MemoryDemo.cs`.
- `BuildReportV1` uses `report += ...` in the loop. Strings in .NET are
  **immutable**, so every `+=` allocates a **brand-new, larger string** and
  copies everything over — thousands of throwaway strings.
- `BuildReportV2` uses one `StringBuilder` buffer and appends into it.

Both produce the **exact same text**. Predict which one allocates more memory.

### Step 2 — PROFILE
Set `Run = Scenario.Memory`, `UseOptimized = false`, **Release** build.
`Debug > Performance Profiler` → tick **Memory Usage** → **Start**.
Look at the **Process Memory (MB)** graph. Surprise: it stays fairly flat.
The GC throws each old string away almost immediately, so memory *in use*
looks healthy. The cost is the allocating and collecting, which you see with
the **.NET Counters** tool (Allocation Rate, % Time in GC) or with
**.NET Object Allocation Tracking** (`System.String` at the top).

The app also prints a quick preview each run:

```
Bytes allocated : ... bytes (... MB)
GC collections (gen0) : ...
```

**Expected:** V1 allocates far more bytes and triggers many more gen-0 garbage
collections than V2. This mirrors the "Without builder vs With builder" split on
your Results slide.

### Step 3 — REVISE
Change one line: `const bool UseOptimized = true;` (switches to `StringBuilder`).

### Step 4 — RE-RUN
Profile again. Allocated bytes drop dramatically (about 24,800 MB down to
about 5 MB) and GC collections fall to almost zero.

**Correctness gate:** both versions must print the **same report length**
(443,335 chars for `RowCount = 20,000`). Same output, far less memory.

| | V1 (`string +=`) | V2 (`StringBuilder`) |
|---|---|---|
| Report length | 443,335 chars | 443,335 chars (same — good) |
| Allocated (3 iterations, sample run) | ~24,800 MB | ~5 MB |
| Gen-0 GC collections | thousands | 0 to a few |
| Sample time | ~6 s | ~15 ms |
| Why | new string every iteration | one growing buffer |

> "24 GB allocated on a 16 GB laptop?" Allocated is not the same as *in use*.
> Almost every string is garbage a moment later and the GC collects it. The cost
> is all that copying and collecting.

---

# Scenario C — MemoryCompare (both versions in one graph)

Set `Run = Scenario.MemoryCompare` (`UseOptimized` is ignored here).
Profile with **.NET Counters**. When the report opens, tick **Allocation Rate**
and **% Time in GC** so they show in the graphs.

The app runs V1, **pauses for 2 seconds**, then runs V2, in a single process.
During V1 you'll see an allocation rate of several GiB per second and up to
about half the time spent in GC, while GC Heap Size stays small. Both drop to
zero for the pause and V2 (V2 takes a few ms, too quick for a counter that
samples once a second). The console prints a side-by-side table:

```
Version             Time (ms)  Allocated (MB)  Gen0 GCs      Length
V1 string +=            2,329        24,805.3     5,624     443,335
V2 StringBuilder            6             5.1         0     443,335
```

(Sample numbers; yours will differ, the ratios won't.)

For a deeper look, profile again with **.NET Object Allocation Tracking**:
`System.String` sits at the top of the Allocations tab, and its backtrace
points straight at `BuildReportV1`.

---

# Bonus — BenchmarkDotNet

The profiler shows **where** time goes in the whole app. BenchmarkDotNet
measures **how fast one method is**, with warm-up, many iterations and statistics.

In a terminal:

```
cd ../ProfilingDemo.Benchmarks
dotnet run -c Release
```

It takes a minute or two. Sample result on .NET 10:

| Method | Rows | Mean | Allocated |
|---|---|---|---|
| Concat | 1,000 | 2.6 ms | 18,651 KB |
| Builder | 1,000 | 22 µs | 86 KB |
| Concat | 10,000 | 325 ms | 2,045,870 KB |
| Builder | 10,000 | 0.34 ms | 842 KB |

10× more rows made `Concat` about 126× slower. That's the O(n²) fingerprint.
Try `dotnet run -c Debug`: BenchmarkDotNet refuses to measure non-optimized code.

---

# Bonus — dotnet-counters (works anywhere, even in containers)

```
dotnet tool install -g dotnet-counters
```

1. Set `Run = Scenario.Memory`, `UseOptimized = false`, and run from a terminal:
   `dotnet run -c Release`
2. In a second terminal: `dotnet-counters monitor -n ProfilingDemo`
3. Watch the allocated-bytes counter race up and the GC collection count climb.
   Flip to V2 and run again: barely a blip.
