using System.Diagnostics;
using DiscreteEventSimulation.TrackA.Models;
using DiscreteEventSimulation.TrackA.Simulation;

namespace DiscreteEventSimulation.TrackA.Analysis
{
    /// <summary>Mittelwert, Stichproben-Standardabweichung und 95%-Konfidenzintervall über R Replikationen.</summary>
    public sealed record ConfidenceInterval(double Mean, double StdDev, int Count)
    {
        public double StandardError => Count > 0 ? StdDev / Math.Sqrt(Count) : double.NaN;
        public double HalfWidth => 1.96 * StandardError;
        public double Lower => Mean - HalfWidth;
        public double Upper => Mean + HalfWidth;
        public bool Contains(double x) => x >= Lower && x <= Upper;

        public static ConfidenceInterval From(IReadOnlyList<double> values)
        {
            int n = values.Count;
            double mean = values.Average();
            double ss = 0.0;
            foreach (double v in values) ss += (v - mean) * (v - mean);
            double s = n > 1 ? Math.Sqrt(ss / (n - 1)) : 0.0;
            return new ConfidenceInterval(mean, s, n);
        }
    }

    public sealed class MonteCarloResult
    {
        public required int[] Seeds { get; init; }
        public required double[] MeanW { get; init; }           // W̄_r je Replikation
        public required double[] MeanWExpress { get; init; }
        public required double[] MeanWStandard { get; init; }
        public required double[] MeanL { get; init; }
        public required double[] BlockingProbability { get; init; }
        public required double[] LittleError { get; init; }
        public required double ElapsedMs { get; init; }

        public ConfidenceInterval W => ConfidenceInterval.From(MeanW);
        public ConfidenceInterval WExpress => ConfidenceInterval.From(MeanWExpress);
        public ConfidenceInterval WStandard => ConfidenceInterval.From(MeanWStandard);
        public ConfidenceInterval L => ConfidenceInterval.From(MeanL);
        public ConfidenceInterval PBlock => ConfidenceInterval.From(BlockingProbability);
    }

    public static class MonteCarlo
    {
        /// <summary>Prime-Stride-Seed laut Aufgabenblatt: reproduzierbar und je Replikation verschieden.</summary>
        public static int SeedFor(int r) => 42 + r * 104729;

        /// <summary>
        /// R unabhängige Replikationen mit Parallel.For. Jede Replikation erzeugt ihre eigenen
        /// Random-Instanzen und schreibt nur in ihren eigenen Array-Index r -> kein Lock nötig,
        /// und das Ergebnis ist unabhängig von der Thread-Reihenfolge.
        /// </summary>
        public static MonteCarloResult Run(PaintShopConfig cfg, int replications, bool parallel = true)
        {
            if (replications < 2) throw new ArgumentOutOfRangeException(nameof(replications));
            var runCfg = cfg with { KeepBodies = false, TraceUntil = 0.0 };

            var seeds = new int[replications];
            var w = new double[replications];
            var wE = new double[replications];
            var wS = new double[replications];
            var l = new double[replications];
            var pb = new double[replications];
            var err = new double[replications];

            void One(int r)
            {
                int seed = SeedFor(r);
                var res = PaintShopSimulation.Run(runCfg, seed);
                seeds[r] = seed;
                w[r] = res.Total.MeanSystemTime;
                wE[r] = res.Express.MeanSystemTime;
                wS[r] = res.Standard.MeanSystemTime;
                l[r] = res.Total.MeanInSystem;
                pb[r] = res.Total.BlockingProbability;
                err[r] = res.Total.LittleErrorSystem;
            }

            var sw = Stopwatch.StartNew();
            if (parallel) Parallel.For(0, replications, One);
            else for (int r = 0; r < replications; r++) One(r);
            sw.Stop();

            return new MonteCarloResult
            {
                Seeds = seeds,
                MeanW = w,
                MeanWExpress = wE,
                MeanWStandard = wS,
                MeanL = l,
                BlockingProbability = pb,
                LittleError = err,
                ElapsedMs = sw.Elapsed.TotalMilliseconds
            };
        }
    }
}
