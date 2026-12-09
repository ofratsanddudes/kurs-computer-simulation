using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SFunctionSimulation.TrackA.Analysis;
using SFunctionSimulation.TrackA.Core;
using SFunctionSimulation.TrackA.Models;
using SFunctionSimulation.TrackA.Solvers;

namespace SFunctionSimulation.TrackA.Tests
{
    /// <summary>dx/dt = lambda * x, exakte Lösung x(t) = x0 * exp(lambda * t).</summary>
    internal class ExponentialDecay : ISFunction
    {
        public double Lambda { get; set; } = -1.0;
        public int StateDimension => 1;
        public int InputDimension => 0;
        public int OutputDimension => 1;
        public double[] ComputeDerivatives(double t, double[] x, double[] u) => new[] { Lambda * x[0] };
        public double[] ComputeOutputs(double t, double[] x, double[] u) => (double[])x.Clone();
    }

    [TestClass]
    public class SolverTests
    {
        private static double GlobalError(SolverType type, double h, double tEnd = 1.0)
        {
            var sys = new ExponentialDecay();
            double[] x = { 1.0 };
            int n = (int)Math.Round(tEnd / h);
            for (int k = 0; k < n; k++) x = OdeSolver.Step(type, sys, k * h, x, Array.Empty<double>(), h);
            return Math.Abs(x[0] - Math.Exp(-tEnd));
        }

        [TestMethod]
        public void Heun_OneStep_MatchesHandCalculation()
        {
            // dx/dt = -x, x0 = 1, h = 0,1:
            // k1 = -1, k2 = -(1 - 0,1) = -0,9, x1 = 1 + 0,05 * (-1,9) = 0,905
            double[] x1 = HeunSolver.Step(new ExponentialDecay(), 0.0, new[] { 1.0 }, Array.Empty<double>(), 0.1);
            Assert.AreEqual(0.905, x1[0], 1e-12);
        }

        [TestMethod]
        public void Solvers_HaveTheoreticalOrder_OnExponentialDecay()
        {
            // Halbieren von h teilt den globalen Fehler durch 2^p
            foreach (var type in Enum.GetValues<SolverType>())
            {
                double p = Math.Log(GlobalError(type, 0.02) / GlobalError(type, 0.01)) / Math.Log(2.0);
                Assert.AreEqual(OdeSolver.Order(type), p, 0.1, $"{type}: gemessene Ordnung {p:F3}");
            }
        }

        [TestMethod]
        public void Solvers_DoNotMutateInputState()
        {
            var motor = new ThermalServoMotor();
            double[] x = { 1.0, 2.0, 0.3, 0.1, 50.0 };
            double[] copy = (double[])x.Clone();
            double[] u = { 2.0, 0.5 };
            foreach (var type in Enum.GetValues<SolverType>())
            {
                double[] next = OdeSolver.Step(type, motor, 0.0, x, u, 0.001);
                CollectionAssert.AreEqual(copy, x, $"{type} hat x verändert");
                Assert.AreNotSame(x, next);
            }
        }

        [TestMethod]
        public void Benchmark_SmoothScenario_ShowsOrders_1_2_4()
        {
            var rows = SolverBenchmark.Run(SolverBenchmark.SmoothScenario(), new[] { 0.0005, 0.001, 0.002 });
            foreach (var type in Enum.GetValues<SolverType>())
            {
                double p = rows.Where(r => r.Solver == type && r.ObservedOrder.HasValue).Average(r => r.ObservedOrder!.Value);
                Assert.AreEqual(OdeSolver.Order(type), p, 0.15, $"{type}: p = {p:F2}");
            }
        }

        [TestMethod]
        public void Benchmark_LoadProfile_OrderCollapses_DueToNonSmoothRightHandSide()
        {
            // Sättigung, Clamping und Derating machen f(t, x, u) unstetig bzw. knickbehaftet.
            // Die Schaltzeitpunkte liegen nicht auf dem Zeitgitter -> RK4 verliert seine Ordnung 4.
            var rows = SolverBenchmark.Run(new SimulationSettings(), new[] { 0.002, 0.010 },
                                           new[] { SolverType.RungeKutta4 });
            double p = rows.Single(r => r.ObservedOrder.HasValue).ObservedOrder!.Value;
            Assert.IsTrue(p < 2.0, $"Erwartet deutlich unter 4, gemessen p = {p:F2}");
            Assert.IsTrue(rows.All(r => r.MaxAngleError < 0.1), "RK4 bleibt trotzdem genau (< 0,1 rad).");
        }

        [TestMethod]
        public void EulerStabilityLimit_ShrinksWithHotWinding()
        {
            // Offener Kreis, 24-V-Sprung, Temperatur eingefroren (C_th riesig):
            // lambda_el ≈ -R_A(T)/L_A  ->  h_max ≈ 2 L_A / R_A(T)
            //   20 °C: R = 2,000 Ohm -> h_max ≈ 51 ms   -> h = 40 ms stabil
            //  120 °C: R = 2,786 Ohm -> h_max ≈ 36 ms   -> h = 40 ms instabil
            Assert.IsTrue(double.IsFinite(OpenLoopEulerOmega(20.0, 0.040)));
            Assert.AreEqual(OpenLoopReferenceOmega(20.0), OpenLoopEulerOmega(20.0, 0.040), 0.5);

            double hot = OpenLoopEulerOmega(120.0, 0.040);
            Assert.IsTrue(!double.IsFinite(hot) || Math.Abs(hot) > 1e4, $"Euler müsste bei 120 °C divergieren: {hot:E2}");
        }

        private static ThermalServoMotor FrozenTemperatureMotor() => new()
        {
            OpenLoopVoltage = 24.0,
            Cth = 1e12 // Temperatur bleibt praktisch konstant
        };

        private static double OpenLoopEulerOmega(double tCu, double h, double tEnd = 8.0)
        {
            var m = FrozenTemperatureMotor();
            double[] x = { 0, 0, 0, 0, tCu };
            double[] u = { 0, 0 };
            int n = (int)Math.Round(tEnd / h);
            for (int k = 0; k < n; k++) x = EulerExplicitSolver.Step(m, k * h, x, u, h);
            return x[ThermalServoMotor.IdxOmega];
        }

        private static double OpenLoopReferenceOmega(double tCu)
        {
            var m = FrozenTemperatureMotor();
            // stationär: k_m * u / (R(T) * d + k_m * k_e)
            return m.Km * 24.0 / (m.ResistanceAt(tCu) * m.D + m.Km * m.Ke);
        }
    }
}
