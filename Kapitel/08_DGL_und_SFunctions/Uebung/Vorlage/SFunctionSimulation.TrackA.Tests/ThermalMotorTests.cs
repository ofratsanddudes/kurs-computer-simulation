using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SFunctionSimulation.TrackA.Analysis;
using SFunctionSimulation.TrackA.Models;
using SFunctionSimulation.TrackA.Solvers;

namespace SFunctionSimulation.TrackA.Tests
{
    [TestClass]
    public class ThermalMotorTests
    {
        [TestMethod]
        public void IdleSpeed_ConstantResistance_Reaches200RadPerSecond()
        {
            // Analytischer Grenzfall aus Stufe 1 (Bewertungskriterium): omega_inf = 200 rad/s für t -> 8 s
            var motor = new ThermalServoMotor { OpenLoopVoltage = 24.0, TemperatureDependentResistance = false };
            Assert.AreEqual(200.0, motor.TheoreticalIdleSpeed(24.0), 1e-9);

            double[] x = ThermalServoMotor.InitialState();
            double[] u = { 0.0, 0.0 };
            double h = 0.001;
            for (int k = 0; k < 8000; k++) x = RungeKutta4Solver.Step(motor, k * h, x, u, h);

            double omega = x[ThermalServoMotor.IdxOmega];
            Assert.IsTrue(Math.Abs(omega - 200.0) / 200.0 < 2e-4, $"omega(8 s) = {omega:F4} rad/s");
        }

        [TestMethod]
        public void CopperResistance_FollowsAlphaCu()
        {
            var m = new ThermalServoMotor();
            Assert.AreEqual(2.0, m.ResistanceAt(20.0), 1e-12);
            Assert.AreEqual(2.0 * (1 + 0.00393 * 60), m.ResistanceAt(80.0), 1e-12);   // 2,4716 Ohm
            Assert.AreEqual(2.786, m.ResistanceAt(120.0), 1e-3);                      // +39,3 %
        }

        [TestMethod]
        public void DeratingCurve_IsLinearBetween80And120()
        {
            var d = new ThermalDerating();
            Assert.AreEqual(24.0, d.MaxVoltage(20.0), 1e-12);
            Assert.AreEqual(24.0, d.MaxVoltage(80.0), 1e-12);
            Assert.AreEqual(18.0, d.MaxVoltage(100.0), 1e-12);
            Assert.AreEqual(12.0, d.MaxVoltage(120.0), 1e-12);
            Assert.AreEqual(12.0, d.MaxVoltage(200.0), 1e-12);
        }

        [TestMethod]
        public void ThermalEquation_MatchesHandCalculation()
        {
            // i_A = 5 A, T = 20 °C: P_V = 2 * 25 = 50 W, Kühlung 0 -> dT/dt = 50 / 1,5 = 33,33 K/s
            var m = new ThermalServoMotor { OpenLoopVoltage = 0.0 };
            double[] dx = m.ComputeDerivatives(0, new[] { 5.0, 0, 0, 0, 20.0 }, new[] { 0.0, 0.0 });
            Assert.AreEqual(50.0 / 1.5, dx[ThermalServoMotor.IdxTemperature], 1e-9);

            // ohne Strom kühlt die Wicklung: T = 60 °C -> dT/dt = -(40 / 2) / 1,5 = -13,33 K/s
            dx = m.ComputeDerivatives(0, new[] { 0.0, 0, 0, 0, 60.0 }, new[] { 0.0, 0.0 });
            Assert.AreEqual(-20.0 / 1.5, dx[ThermalServoMotor.IdxTemperature], 1e-9);
        }

        [TestMethod]
        public void ContinuousLoad_HeatsAbove80_AndDeratingLimitsVoltage()
        {
            // A.4: Dauerlast -> T_Cu > 80 °C, |u_A| <= u_max(T_Cu) in jedem Schritt, u_max wirklich reduziert
            var s = new SimulationSettings { Load = LoadProfile.Continuous(0.6), EndTime = 8.0 };
            var tr = SimulationRunner.Run(s);

            Assert.IsFalse(tr.Diverged);
            Assert.IsTrue(tr.MaxTemperature > 80.0, $"T_max = {tr.MaxTemperature:F1} °C");
            Assert.IsTrue(tr.MaxVoltageLimitViolation() <= 1e-12, "u_A überschreitet u_max(T_Cu)");
            Assert.IsTrue(tr.VoltageLimit.Min() < 24.0 - 1.0, "Derating hat u_max nicht abgesenkt");
        }

        [TestMethod]
        public void Derating_ReducesPeakTemperature()
        {
            var with = SimulationRunner.Run(new SimulationSettings { Derating = true });
            var without = SimulationRunner.Run(new SimulationSettings { Derating = false });
            Assert.IsTrue(without.MaxTemperature - with.MaxTemperature > 50.0,
                $"mit {with.MaxTemperature:F0} °C, ohne {without.MaxTemperature:F0} °C");
            Assert.IsTrue(without.VoltageLimit.All(v => v == 24.0));
        }
    }
}
