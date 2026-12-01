using System.Diagnostics;
using MultithreadingBenchmark.TrackB.Simulation;

namespace MultithreadingBenchmark.TrackB.Benchmarks
{
    public record ScalingResult(
        int Threads,
        double ElapsedMilliseconds,
        double MsPerStep,
        double Speedup,
        double Efficiency,
        double SerialFraction,
        double GridShare);

    public static class Amdahl
    {
        /// <summary>S(p) = 1 / (s + (1 - s)/p)</summary>
        public static double Speedup(int p, double s)
        {
            if (p <= 0) throw new ArgumentOutOfRangeException(nameof(p));
            if (s < 0.0 || s > 1.0) throw new ArgumentOutOfRangeException(nameof(s));
            return 1.0 / (s + (1.0 - s) / p);
        }

        /// <summary>s = (1/S - 1/p) / (1 - 1/p), für p = 1 nicht definiert (NaN).</summary>
        public static double SerialFraction(double measuredSpeedup, int p)
        {
            if (p <= 1 || measuredSpeedup <= 0) return double.NaN;
            double s = (1.0 / measuredSpeedup - 1.0 / p) / (1.0 - 1.0 / p);
            return Math.Clamp(s, 0.0, 1.0);
        }
    }

    public static class SwarmBenchmark
    {
        /// <summary>p ∈ {1, 2, 4, …, Pmax} (Pmax wird ergänzt, falls keine Zweierpotenz).</summary>
        public static int[] DefaultThreadCounts(int pMax)
        {
            var list = new List<int>();
            for (int p = 1; p <= pMax; p *= 2) list.Add(p);
            if (!list.Contains(pMax)) list.Add(pMax);
            return list.ToArray();
        }

        /// <summary>JIT-Warmup für sequentiellen und parallelen Pfad.</summary>
        public static void Warmup(int threads = 2)
        {
            var sim = new SwarmSimulation(5_000, seed: 1);
            for (int k = 0; k < 3; k++)
            {
                sim.Step(0.016, 1);
                sim.Step(0.016, Math.Max(2, threads));
            }
        }

        /// <summary>
        /// Reproduzierbare Skalierungsreihe: Für jedes p startet eine frische Simulation mit Seed 42,
        /// führt warmupSteps (unvermessen) und danach steps vermessene Schritte aus.
        /// Die Arbeit ist damit für jedes p exakt identisch.
        /// </summary>
        public static List<ScalingResult> RunScalingSeries(
            int agentCount, int steps, double dt, IReadOnlyList<int> threadCounts,
            int warmupSteps = 3,
            IProgress<ScalingResult>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Warmup(threadCounts.Max());

            var results = new List<ScalingResult>();
            double t1 = double.NaN;

            foreach (int p in threadCounts.Prepend(1).Distinct())
            {
                cancellationToken.ThrowIfCancellationRequested();

                var sim = new SwarmSimulation(agentCount, seed: 42);
                for (int k = 0; k < warmupSteps; k++) sim.Step(dt, p, cancellationToken);

                double gridMs = 0.0;
                var sw = Stopwatch.StartNew();
                for (int k = 0; k < steps; k++)
                {
                    sim.Step(dt, p, cancellationToken);
                    gridMs += sim.LastGridMs;
                }
                sw.Stop();

                double tp = sw.Elapsed.TotalMilliseconds;
                if (p == 1) t1 = tp;

                double speedup = t1 / tp;
                var result = new ScalingResult(
                    Threads: p,
                    ElapsedMilliseconds: tp,
                    MsPerStep: tp / steps,
                    Speedup: speedup,
                    Efficiency: speedup / p,
                    SerialFraction: Amdahl.SerialFraction(speedup, p),
                    GridShare: gridMs / tp);

                results.Add(result);
                progress?.Report(result);
            }

            return results;
        }
    }
}
