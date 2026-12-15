using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SFunctionSimulation.Core;
using SFunctionSimulation.Models;
using SFunctionSimulation.Solvers;

namespace SFunctionSimulation.Tests
{
    /// <summary>
    /// Testmodell eines ungedämpften Feder-Masse-Schwingers zur Verifikation der Energieerhaltung mit RK4.
    /// m * x'' + c * x = 0
    /// x_1 = x (Auslenkung), x_2 = v (Geschwindigkeit)
    /// </summary>
    public class UndampedHarmonicOscillator : ISFunction
    {
        public double Mass { get; set; } = 2.0;       // [kg]
        public double Stiffness { get; set; } = 50.0;  // [N/m]

        public int StateDimension => 2;
        public int InputDimension => 0;
        public int OutputDimension => 2;

        public double[] ComputeDerivatives(double t, double[] x, double[] u)
        {
            double pos = x[0];
            double vel = x[1];

            double dpos_dt = vel;
            double dvel_dt = -(Stiffness / Mass) * pos;

            return new double[] { dpos_dt, dvel_dt };
        }

        public double[] ComputeOutputs(double t, double[] x, double[] u)
        {
            return (double[])x.Clone();
        }

        public double TotalEnergy(double[] x)
        {
            double pos = x[0];
            double vel = x[1];
            double eKin = 0.5 * Mass * vel * vel;
            double ePot = 0.5 * Stiffness * pos * pos;
            return eKin + ePot;
        }
    }

    [TestClass]
    public class SFunctionTests
    {
        [TestMethod]
        public void TestHarmonicOscillatorEnergyConservationRK4()
        {
            // Verifiziert, dass RK4 über 1000 Zeitschritte die Gesamtenergie eines Hamiltonschen Systems
            // (ungedämpfter Schwinger) mit extrem hoher Genauigkeit (< 1e-4 relativer Fehler) erhält.
            var oscillator = new UndampedHarmonicOscillator { Mass = 1.0, Stiffness = 100.0 };
            double[] x = new double[] { 1.5, 0.0 }; // Start: 1.5 m ausgelenkt, v = 0 m/s
            double[] u = Array.Empty<double>();

            double initialEnergy = oscillator.TotalEnergy(x);
            Assert.IsTrue(initialEnergy > 0.0);

            double dt = 0.01; // 10 ms
            int steps = 1000;  // 10 Sekunden Simulation

            for (int i = 0; i < steps; i++)
            {
                x = RungeKutta4Solver.Step(oscillator, i * dt, x, u, dt);
            }

            double finalEnergy = oscillator.TotalEnergy(x);
            double relError = Math.Abs(finalEnergy - initialEnergy) / initialEnergy;

            Assert.IsTrue(relError < 1e-4,
                $"RK4 verletzt Energieerhaltung unzulässig stark: Rel. Fehler = {relError:E3}");
        }

        [TestMethod]
        public void TestLinearSledTerminalVelocityStage1Verification()
        {
            // Stufe 1 (Basisaufgabe):
            // 1D-Linearschlitten im offenen Kreis: m = 1.0 kg, d = 2.0 N*s/m, u_0 = 3.0 N, F_stör = 0 N
            // Analytisch: v_inf = u_0 / d = 1.5 m/s (Zeitkonstante T = m / d = 0.5 s)
            var sled = new LinearSledWithAntiWindup();
            double uConst = 3.0;
            double fDisturbance = 0.0;

            double expectedVInf = LinearSledWithAntiWindup.TheoreticalTerminalVelocity(uConst, sled.Damping);
            Assert.AreEqual(1.5, expectedVInf, 1e-9);

            // Simuliere mit RK4 bis stationärer Zustand erreicht ist (t = 5.0 s = 10 * T)
            double dt = 0.001;
            int steps = 5000;
            double[] x = new double[2] { 0.0, 0.0 }; // [x, v]

            var openLoopModel = new LinearSledOpenLoopModel(sled.Mass, sled.Damping);
            double[] u = new double[] { uConst, fDisturbance };

            for (int i = 0; i < steps; i++)
            {
                x = RungeKutta4Solver.Step(openLoopModel, i * dt, x, u, dt);
            }

            double simulatedVelocity = x[1];
            double relDiff = Math.Abs(simulatedVelocity - expectedVInf) / expectedVInf;

            // Stationäre Geschwindigkeit weicht um weniger als 0.01 % ab
            Assert.AreEqual(1.5, simulatedVelocity, 1e-3, "Stationäre Endgeschwindigkeit weicht ab!");
            Assert.IsTrue(relDiff < 0.0001, $"Relativer Fehler {relDiff:P4} überschreitet Toleranz!");
        }

        [TestMethod]
        public void TestAntiWindupClampingHaltsIntegrator()
        {
            // Verifiziert am 1D-Linearschlitten (w = 1.0 m, uMax = 3.0 N), dass Anti-Windup Clamping
            // das unkontrollierte Anwachsen des I-Anteils x_i während der Sättigung verhindert.
            var sledClamped = new LinearSledWithAntiWindup { AntiWindupEnabled = true };
            var sledUnclamped = new LinearSledWithAntiWindup { AntiWindupEnabled = false };

            double[] xClamped = new double[3];
            double[] xUnclamped = new double[3];
            double[] u = new double[2] { 1.0, 0.0 }; // Sollwertsprung w = 1.0 m, F_stör = 0 N

            double maxXiClamped = 0.0;
            double maxXiUnclamped = 0.0;

            double dt = 0.001;
            for (int i = 0; i < 4000; i++)
            {
                xClamped = RungeKutta4Solver.Step(sledClamped, i * dt, xClamped, u, dt);
                xUnclamped = RungeKutta4Solver.Step(sledUnclamped, i * dt, xUnclamped, u, dt);

                maxXiClamped = Math.Max(maxXiClamped, Math.Abs(xClamped[2]));
                maxXiUnclamped = Math.Max(maxXiUnclamped, Math.Abs(xUnclamped[2]));
            }

            Assert.IsTrue(maxXiClamped <= 0.12,
                $"Mit Clamping muss |x_i| klein bleiben (<= 0.12 m*s), war aber {maxXiClamped:F3}");
            Assert.IsTrue(maxXiUnclamped > maxXiClamped * 5.0,
                $"Ohne Anti-Windup muss |x_i| mindestens Faktor 5 höher liegen: Unclamped={maxXiUnclamped:F3}, Clamped={maxXiClamped:F3}");
        }

        [TestMethod]
        public void TestEulerExplicitInstabilityAndStabilityLimit()
        {
            // (a) Ungedämpfter Oszillator: Euler schaukelt Energie auf (|1 + i*omega*h| > 1 für jedes h > 0),
            //     RK4 erhält sie praktisch exakt.
            var osc = new UndampedHarmonicOscillator { Mass = 1.0, Stiffness = 100.0 };
            double[] xE = { 1.5, 0.0 };
            double[] xR = { 1.5, 0.0 };
            double[] noInput = Array.Empty<double>();
            double e0 = osc.TotalEnergy(xE);
            double h = 0.01;
            for (int i = 0; i < 1000; i++)
            {
                xE = EulerExplicitSolver.Step(osc, i * h, xE, noInput, h);
                xR = RungeKutta4Solver.Step(osc, i * h, xR, noInput, h);
            }
            double ratioEuler = osc.TotalEnergy(xE) / e0;
            double relErrRk4 = Math.Abs(osc.TotalEnergy(xR) - e0) / e0;
            Assert.IsTrue(ratioEuler > 2.0, $"Euler sollte Energie aufschaukeln: E/E0 = {ratioEuler:E3}");
            Assert.IsTrue(relErrRk4 < 1e-4, $"RK4-Energiefehler zu groß: {relErrRk4:E3}");

            // (b) Steifer Servomotor (24-V-Sprung, ohne Regler): lambda_el ≈ -39 1/s
            //     => h_max,Euler = 2/|lambda_el| ≈ 51 ms
            var motor = new DCMotorWithAntiWindup();
            var model = new MotorStage1Model(motor.RA, motor.LA, motor.Km, motor.Ke, motor.J, motor.D);
            double[] u = { 24.0, 0.0 };

            double omegaEulerStable = SimulateOmega(model, u, 0.045, useEuler: true);  // unter der Grenze
            double omegaEulerUnstable = SimulateOmega(model, u, 0.055, useEuler: true); // über der Grenze
            double omegaRk4 = SimulateOmega(model, u, 0.055, useEuler: false);

            Assert.AreEqual(200.0, omegaEulerStable, 0.5, "Euler muss bei h = 45 ms noch konvergieren.");
            Assert.IsTrue(!double.IsFinite(omegaEulerUnstable) || Math.Abs(omegaEulerUnstable) > 1e4,
                $"Euler muss bei h = 55 ms divergieren, omega = {omegaEulerUnstable:E3}");
            Assert.AreEqual(200.0, omegaRk4, 0.5, "RK4 muss bei h = 55 ms stabil bleiben.");
        }

        private static double SimulateOmega(ISFunction model, double[] u, double h, bool useEuler, double tEnd = 8.0)
        {
            double[] x = new double[model.StateDimension];
            int steps = (int)Math.Round(tEnd / h);
            for (int i = 0; i < steps; i++)
            {
                x = useEuler
                    ? EulerExplicitSolver.Step(model, i * h, x, u, h)
                    : RungeKutta4Solver.Step(model, i * h, x, u, h);
            }
            return x[1];
        }

        private class MotorStage1Model : ISFunction
        {
            // 1. Ungedämpfter Schwinger: Expliziter Euler pumpt Energie auf, RK4 bleibt stabil
            var osc = new UndampedHarmonicOscillator { Mass = 1.0, Stiffness = 100.0 };
            double[] xEuler = new double[] { 1.5, 0.0 };
            double e0 = osc.TotalEnergy(xEuler);
            for (int i = 0; i < 200; i++)
            {
                xEuler = EulerExplicitSolver.Step(osc, i * 0.01, xEuler, Array.Empty<double>(), 0.01);
            }
            Assert.IsTrue(osc.TotalEnergy(xEuler) > e0 * 1.2, "Expliziter Euler muss beim Schwinger Energie aufpumpen!");

            // 2. Offener 1D-Linearschlitten (T = m/d = 0.5 s => h_max,Euler = 1.0 s): Bei h = 1.1 s divergiert Euler, RK4 bleibt stabil
            var sledOpen = new LinearSledOpenLoopModel(1.0, 2.0);
            double[] xSledEuler = new double[2];
            double[] xSledRk4 = new double[2];
            double[] u = new double[] { 3.0, 0.0 };
            for (int i = 0; i < 20; i++)
            {
                xSledEuler = EulerExplicitSolver.Step(sledOpen, i * 1.1, xSledEuler, u, 1.1);
                xSledRk4 = RungeKutta4Solver.Step(sledOpen, i * 1.1, xSledRk4, u, 1.1);
            }
            Assert.IsTrue(Math.Abs(xSledEuler[1]) > 10.0 || double.IsNaN(xSledEuler[1]), "Euler muss bei h=1.1 s divergieren!");
            Assert.AreEqual(1.5, xSledRk4[1], 0.01, "RK4 muss bei h=1.1 s auf v_inf = 1.5 m/s konvergieren!");
        }
        */

        private class LinearSledOpenLoopModel : ISFunction
        {
            private readonly double _mass, _damping;
            public LinearSledOpenLoopModel(double mass, double damping)
            {
                _mass = mass;
                _damping = damping;
            }

            public int StateDimension => 2;
            public int InputDimension => 2;
            public int OutputDimension => 2;

            public double[] ComputeDerivatives(double t, double[] x, double[] u)
            {
                double v = x[1];
                double uForce = u[0];
                double fDist = u[1];

                double dx_dt = v;
                double dv_dt = (uForce - _damping * v - fDist) / _mass;

                return new double[] { dx_dt, dv_dt };
            }

            public double[] ComputeOutputs(double t, double[] x, double[] u) => (double[])x.Clone();
        }
    }
}
