using System.Text;

namespace ProfilingDemo;

/// <summary>
/// A MEMORY / allocation workload used to demonstrate profiling.
///
/// Real-world framing:
///   Building a big text blob in a loop is everywhere — generating a CSV
///   export, an HTML/email body, a log file, a JSON dump, an SQL script.
///   The classic bug is using `string +=` inside the loop.
///
///   Strings in .NET are IMMUTABLE. So `report += "..."` doesn't append —
///   it allocates a BRAND NEW string every single iteration and copies the
///   whole thing over. Build 50,000 rows that way and you allocate tens of
///   thousands of ever-larger throwaway strings, which hammers memory and
///   the garbage collector.
///
///   StringBuilder keeps ONE growing buffer and appends into it. Same output,
///   a tiny fraction of the allocations. This is the difference you'll see in
///   the profiler's Memory Usage / allocation view.
/// </summary>
public static class MemoryDemo
{
    // ─────────────────────────────────────────────────────────────────────
    //  VERSION 1  —  string concatenation in a loop (the allocation bug)
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds a report by concatenating onto a string with `+=`.
    /// Every iteration allocates a new, larger string — lots of garbage.
    /// This is the version you profile FIRST (watch the memory graph climb).
    /// </summary>
    public static string BuildReportV1(int rows)
    {
        string report = "";
        for (int i = 0; i < rows; i++)
        {
            // Each `+=` creates a whole new string and throws the old one away.
            report += "Row " + i + ": value=" + (i * 2) + "\n";
        }
        return report;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  VERSION 2  —  StringBuilder (the fix)
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the exact same report with a single StringBuilder buffer.
    /// One buffer that grows a few times instead of thousands of throwaway
    /// strings. This is the version you profile AFTER revising the code.
    /// </summary>
    public static string BuildReportV2(int rows)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < rows; i++)
        {
            sb.Append("Row ").Append(i).Append(": value=").Append(i * 2).Append('\n');
        }
        return sb.ToString();
    }
}
