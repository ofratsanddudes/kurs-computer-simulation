using System;
using System.Collections.Generic;
using System.Linq;
using SFunctionSimulation.TrackA.Solvers;

namespace SFunctionSimulation.TrackA.Analysis
{
    /// <summary>Eine Zeile der Benchmark-Tabelle.</summary>
    public record BenchmarkRow(SolverType Solver, double StepSize, double MaxAngleError, double? ObservedOrder, bool Diverged)
    {
        public string SolverName => OdeSolver.DisplayName(Solver);
        public string StepSizeMs => $"{StepSize * 1000:0.##} ms";
        public string ErrorText => Diverged ? "divergiert" : MaxAngleError.ToString("E2");
        public string OrderText => ObservedOrder.HasValue ? ObservedOrder.Value.ToString("0.00") : "–";
        public int TheoreticalOrder => OdeSolver.Order(Solver);
    }

    /// <summary>
    /// A.1 / A.4: Maximaler globaler Winkelfehler ||theta_h - theta_ref||_inf gegenüber einer
    /// hochauflösenden RK4-Referenz und experimentelle Konvergenzordnung
    ///   p = ln(e(h1) / e(h2)) / ln(h1 / h2).
    /// </summary>
    public static class SolverBenchmark
    {
        public const double ReferenceStepSize = 0.00005; // 0,05 ms

        public static readonly double[] DefaultStepSizes = { 0.0005, 0.002, 0.010 };

        /// <summary>
        /// Glattes Szenario: kleiner Sollsprung, keine Last -> keine Sättigung, kein Clamping, kein Derating.
        /// Hier zeigen die Verfahren ihre theoretische Ordnung.
        /// </summary>
        public static SimulationSettings SmoothScenario() => new()
        {
            Setpoint = 0.5,
            Load = LoadProfile.None(),
            EndTime = 2.0
        };

        public static SimulationTrace Reference(SimulationSettings scenario)
        {
            var refSettings = scenario.Clone();
            refSettings.Solver = SolverType.RungeKutta4;
            refSettings.StepSize = ReferenceStepSize;
            return SimulationRunner.Run(refSettings);
        }

        /// <summary>
        /// Vergleicht theta_h und theta_ref an den gemeinsamen Zeitpunkten t_k = k*h
        /// (h muss ein ganzzahliges Vielfaches von h_ref sein).
        /// </summary>
        public static double MaxAngleError(SimulationTrace trace, SimulationTrace reference, double h)
        {
            int ratio = (int)Math.Round(h / ReferenceStepSize);
            if (Math.Abs(ratio * ReferenceStepSize - h) > 1e-12)
                throw new ArgumentException("h muss ein Vielfaches von h_ref sein.", nameof(h));

            double maxErr = 0.0;
            for (int k = 0; k < trace.Theta.Count; k++)
            {
                int r = k * ratio;   // gleicher Zeitpunkt in der Referenz (diese hat ratio-mal mehr Punkte)
                if (r >= reference.Theta.Count) break;
                maxErr = Math.Max(maxErr, Math.Abs(trace.Theta[k] - reference.Theta[r]));
            }
            return maxErr;
        }

        public static List<BenchmarkRow> Run(SimulationSettings scenario, IEnumerable<double>? stepSizes = null,
                                             IEnumerable<SolverType>? solvers = null)
        {
            var hs = (stepSizes ?? DefaultStepSizes).OrderBy(h => h).ToList();
            var types = solvers ?? Enum.GetValues<SolverType>();
            var reference = Reference(scenario);   // "Wahrheit": RK4 mit 0,05 ms
            var rows = new List<BenchmarkRow>();

            foreach (var type in types)
            {
                double? prevErr = null, prevH = null;
                foreach (double h in hs)
                {
                    var s = scenario.Clone();
                    s.Solver = type;
                    s.StepSize = h;
                    var trace = SimulationRunner.Run(s);

                    // Fehler gegen Referenz, Ordnung p aus Vergleich mit der vorigen Schrittweite
                    double err = trace.Diverged ? double.PositiveInfinity : MaxAngleError(trace, reference, h);
                    double? order = null;
                    if (!trace.Diverged && prevErr is > 0 && prevH.HasValue && err > 0)
                    {
                        order = Math.Log(err / prevErr.Value) / Math.Log(h / prevH.Value);
                    }
                    rows.Add(new BenchmarkRow(type, h, err, order, trace.Diverged));
                    prevErr = trace.Diverged ? null : err;
                    prevH = h;
                }
            }
            return rows;
        }
    }
}
