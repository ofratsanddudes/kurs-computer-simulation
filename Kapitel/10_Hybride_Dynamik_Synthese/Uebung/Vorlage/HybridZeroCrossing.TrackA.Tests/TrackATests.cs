using HybridZeroCrossing.TrackA.Hybrid;
using HybridZeroCrossing.TrackA.Models;
using HybridZeroCrossing.TrackA.Plc;
using HybridZeroCrossing.TrackA.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HybridZeroCrossing.TrackA.Tests
{
    [TestClass]
    public class TrackATests
    {
        [TestMethod]
        public void TestBisectionHitsStopsWithinTolerance()
        {
            // A.2: Jeder Anschlagstoß liegt auf |z(t*)| < 1e-6 m, der Kolben verlässt nie [0, L]
            var sim = new CylinderSimulation();
            sim.Advance(3.0);

            var impacts = sim.Events.Where(e => e.Kind == HybridEventKind.Impact).ToList();
            Assert.IsTrue(impacts.Count > 0, "Kein Anschlagstoß aufgetreten");
            foreach (var e in impacts)
            {
                Assert.IsTrue(e.Residual < 1e-6, $"|z(t*)| = {e.Residual:E2} m bei t = {e.Time:F4} s");
            }
            Assert.IsTrue(sim.MaxOvershoot < 1e-6, $"Anschlag überschritten um {sim.MaxOvershoot * 1000:F4} mm");
        }

        [TestMethod]
        public void TestImpactEnergyRatioEqualsRestitutionSquared()
        {
            // A.2: Stoß v+ = -e · v-  ->  E+/E- = e^2 = 0.09
            var sim = new CylinderSimulation();
            sim.Advance(1.5);
            double e = sim.Parameters.Restitution;

            foreach (var impact in sim.Events.Where(ev => ev.Kind == HybridEventKind.Impact))
            {
                Assert.AreEqual(e * e, impact.EnergyRatio, 1e-12, $"E+/E- bei t = {impact.Time:F4} s");
            }
        }

        [TestMethod]
        public void TestPlcSampleTimeExactWithClamping()
        {
            // A.3: dt = 3 ms ist kein Teiler von T_SPS = 10 ms, trotzdem liegt jeder Takt exakt auf k · 10 ms
            var sim = new CylinderSimulation(solverStep: 0.003, plcPeriod: 0.01);
            sim.Advance(2.0);

            Assert.IsTrue(sim.MaxSampleTimeError < 1e-9, $"Taktfehler {sim.MaxSampleTimeError:E2} s");
            Assert.AreEqual(201, sim.SampleCount, "Takte 0, 10, ..., 2000 ms erwartet");
            for (int k = 0; k < sim.PlcTrace.Count; k++)
            {
                Assert.AreEqual(k * 0.01, sim.PlcTrace[k].Time, 1e-9, $"Takt {k} verschoben");
            }
        }

        [TestMethod]
        public void TestStepChainSequenceAndDwellTime()
        {
            // A.4: Schrittkette in der richtigen Reihenfolge, Verweilzeit vorne 200 ms ab stabilem S1
            var sim = new CylinderSimulation();
            sim.Advance(3.0);

            var steps = new List<PlcStep>();
            foreach (var s in sim.PlcTrace)
                if (steps.Count == 0 || steps[^1] != s.Step) steps.Add(s.Step);

            var expected = new[] { PlcStep.VerweilenHinten, PlcStep.Ausfahren, PlcStep.VerweilenVorne, PlcStep.Einfahren, PlcStep.VerweilenHinten };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], steps[i], $"Schritt {i}");
            }

            foreach (var (time, _) in sim.ValveSwitches.Where(s => s.Valve == ValvePosition.Einfahren))
            {
                double lastNotS1 = sim.PlcTrace.Where(s => s.Time < time && !s.S1).Max(s => s.Time);
                Assert.AreEqual(0.200 + 0.01, time - lastNotS1, 1e-9, "Verweilzeit vorne ungleich 200 ms");
            }
        }
    }
}
