namespace ProfilingDemo;

/// <summary>
/// A CPU-bound workload used to demonstrate profiling.
///
/// Real-world framing:
///   Counting prime numbers is a stand-in for ANY heavy, CPU-bound job you
///   meet in real systems — think image processing, encryption/hashing,
///   report generation, search ranking, or an analytics batch that crunches
///   numbers on a schedule. The *shape* of the problem is what matters:
///   a loop that does a lot of work per item, called many times.
///
///   The point of the demo is NOT primes. It is this:
///   a small algorithmic change (V1 -> V2) can turn a job that takes
///   seconds into one that takes milliseconds, and the profiler is how
///   you find WHERE that time goes before you touch a single line.
/// </summary>
public static class CpuDemo
{
    // ─────────────────────────────────────────────────────────────────────
    //  VERSION 1  —  the "naive" / unoptimized code (the bottleneck)
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Counts how many primes exist below <paramref name="upperBound"/>.
    /// Uses the slow primality test. This is the version you profile FIRST.
    /// </summary>
    public static int CountPrimesV1(int upperBound)
    {
        int count = 0;
        for (int n = 2; n < upperBound; n++)
        {
            if (IsPrimeNaive(n))
                count++;
        }
        return count;
    }

    /// <summary>
    /// Naive primality test: tries EVERY number from 2 up to n-1.
    /// For a number n this does ~n divisions — very wasteful.
    /// In the profiler this method shows up as the hot path.
    /// </summary>
    private static bool IsPrimeNaive(int number)
    {
        if (number < 2)
            return false;

        // Checks far more divisors than necessary.
        for (int divisor = 2; divisor < number; divisor++)
        {
            if (number % divisor == 0)
                return false;
        }
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────
    //  VERSION 2  —  the optimized code (the "revise" step)
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Same result as V1, but uses the fast primality test.
    /// This is the version you profile AFTER revising the code.
    /// </summary>
    public static int CountPrimesV2(int upperBound)
    {
        int count = 0;
        for (int n = 2; n < upperBound; n++)
        {
            if (IsPrimeFast(n))
                count++;
        }
        return count;
    }

    /// <summary>
    /// Fast primality test with two well-known optimizations:
    ///   1. Only check divisors up to sqrt(number) — a factor above the
    ///      square root always has a matching factor below it.
    ///   2. Skip all even divisors after checking 2.
    /// This turns ~n work per number into ~sqrt(n)/2 work per number.
    /// </summary>
    private static bool IsPrimeFast(int number)
    {
        if (number < 2)
            return false;
        if (number == 2)
            return true;
        if (number % 2 == 0)
            return false;

        // Only odd divisors, only up to the square root.
        int limit = (int)Math.Sqrt(number);
        for (int divisor = 3; divisor <= limit; divisor += 2)
        {
            if (number % divisor == 0)
                return false;
        }
        return true;
    }
}
