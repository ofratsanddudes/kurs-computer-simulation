using System;
using System.Collections.Generic;
using System.Linq;
using TrussFemSolver.TrackA.Fem;

namespace TrussFemSolver.TrackA.Analysis
{
    /// <summary>
    /// Knicknachweis eines einzelnen Stabes. Nur Druckstäbe (N &lt; 0) können knicken.
    /// </summary>
    public sealed record BucklingResult(int ElementId, double NormalForce, double CriticalLoad)
    {
        /// <summary>Ausnutzung eta = |N| / N_knick für Druckstäbe, 0 für Zugstäbe.</summary>
        public double Utilization => NormalForce < 0.0 ? -NormalForce / CriticalLoad : 0.0;

        public bool IsBuckling => Utilization >= 1.0;
    }

    /// <summary>
    /// Ergebnis eines Laststellungs-Inkrements.
    /// </summary>
    public sealed class CraneState
    {
        public double Position { get; init; }
        public double Load { get; init; }
        public FemSolution Solution { get; init; } = null!;
        public IReadOnlyDictionary<int, BucklingResult> Buckling { get; init; } = new Dictionary<int, BucklingResult>();

        public double MaxTension { get; init; }
        public double MaxCompression { get; init; }   // negativ
        public double MaxAbsForce => Math.Max(MaxTension, -MaxCompression);

        public double MinDeflectionY { get; init; }    // größte Durchbiegung nach unten (negativ)
        public int MinDeflectionNodeId { get; init; }

        public BucklingResult? Critical { get; init; } // höchste Knickausnutzung
        public bool AnyBuckling => Buckling.Values.Any(b => b.IsBuckling);

        public double SumFx => Solution.SumFx;
        public double SumFy => Solution.SumFy;
        public double SumMoment { get; init; }         // Momentensumme um den Ursprung [Nm]
        public bool IsEquilibriumSatisfied => Solution.IsEquilibriumSatisfied && Math.Abs(SumMoment) < 1e-6;
    }

    public static class CraneAnalysis
    {
        public const double NominalLoadN = 50_000.0;
        public const double OverloadN = 100_000.0;

        /// <summary>
        /// Ein Inkrement der Wanderlast: Last verteilen, K_ff u_f = f_f per Cholesky lösen,
        /// Stabkräfte, Knicknachweis und Gleichgewicht auswerten.
        /// </summary>
        public static CraneState Evaluate(PortalCrane crane, double x, double loadN)
        {
            crane.ApplyTrolleyLoad(x, loadN);
            var model = crane.Model;
            var solution = CholeskySolver.Solve(model);

            var buckling = new Dictionary<int, BucklingResult>(model.Elements.Count);
            foreach (var elem in model.Elements)
            {
                double n = solution.ElementForces[elem.Id];
                double nCrit = elem.ComputeEulerBucklingLoad(crane.Section.OuterDiameter, crane.Section.WallThickness);
                buckling[elem.Id] = new BucklingResult(elem.Id, n, nCrit);
            }

            var u = solution.Displacements;
            var lowest = model.Nodes.OrderBy(nd => u[nd.DofY]).First();

            return new CraneState
            {
                Position = Math.Clamp(x, crane.TrackStart, crane.TrackEnd),
                Load = loadN,
                Solution = solution,
                Buckling = buckling,
                MaxTension = Math.Max(0.0, solution.ElementForces.Values.Max()),
                MaxCompression = Math.Min(0.0, solution.ElementForces.Values.Min()),
                MinDeflectionY = u[lowest.DofY],
                MinDeflectionNodeId = lowest.Id,
                Critical = buckling.Values.OrderByDescending(b => b.Utilization).First(),
                SumMoment = ComputeMomentSum(model, solution)
            };
        }

        /// <summary>
        /// Zusätzliche Invariante: Momentengleichgewicht um den Ursprung, M = sum(x Fy - y Fx)
        /// über äußere Lasten und Lagerreaktionen (unverformte Geometrie, Theorie 1. Ordnung).
        /// </summary>
        public static double ComputeMomentSum(GlobalStiffnessMatrix model, FemSolution solution)
        {
            double m = 0.0;
            foreach (var node in model.Nodes)
            {
                double fx = model.ExternalForces[node.DofX] + solution.ReactionForces.GetValueOrDefault(node.DofX, 0.0);
                double fy = model.ExternalForces[node.DofY] + solution.ReactionForces.GetValueOrDefault(node.DofY, 0.0);
                m += node.X * fy - node.Y * fx;
            }
            return m;
        }

        /// <summary>
        /// Lastfahrt über die gesamte Laufbahn in festen Schritten (für Bericht und Tests).
        /// </summary>
        public static List<CraneState> Sweep(PortalCrane crane, double loadN, double step)
        {
            var states = new List<CraneState>();
            int count = (int)Math.Round((crane.TrackEnd - crane.TrackStart) / step);
            for (int i = 0; i <= count; i++)
            {
                states.Add(Evaluate(crane, crane.TrackStart + i * step, loadN));
            }
            return states;
        }
    }
}
