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
        private static List<HybridEvent> Impacts(CylinderSimulation sim) =>
            sim.Events.Where(e => e.Kind == HybridEventKind.Impact).ToList();

        // ------------------------------------------------------------------ A.1 Pneumatik-Modell

        [TestMethod]
        public void TestPressurePt1MatchesAnalyticSolution()
        {
            // In der Endlage haftet der Kolben, nur die Kammern füllen sich: p(t) = p_soll + (p_start - p_soll) · e^(-t/tau)
            var model = new PneumaticCylinderModel();
            double[] x = model.InitialState();
            model.Valve = ValvePosition.Ausfahren; // Kammer 1 -> p0, Kammer 2 -> p_amb
            var p = model.P;

            // Haftkraft künstlich hoch, damit der Kolben während des Tests nicht losbricht
            p.StaticFriction = 1e9;
            var solver = new HybridSolver();
            var events = new List<HybridEvent>();
            double t = 0.0, dt = 0.001;
            for (int k = 0; k < 100; k++) { x = solver.Step(model, t, x, dt, events); t += dt; }

            double p1Exact = p.SupplyPressure + (p.AmbientPressure - p.SupplyPressure) * Math.Exp(-t / p.PressureTimeConstant);
            double p2Exact = p.AmbientPressure + (p.SupplyPressure - p.AmbientPressure) * Math.Exp(-t / p.PressureTimeConstant);
            Assert.AreEqual(p1Exact, x[2], 1e-3, "p1 weicht von der PT1-Lösung ab");
            Assert.AreEqual(p2Exact, x[3], 1e-3, "p2 weicht von der PT1-Lösung ab");
            Assert.AreEqual(0.0, x[0], 0.0, "Kolben hat sich trotz Haftung bewegt");
            Assert.AreEqual(0, events.Count);
        }

        [TestMethod]
        public void TestFreeMotionEquationAtRelease()
        {
            // Direkt nach dem Losbrechen: m·a = p1·A1 - p2·A2 - d·0 - F_C (Reibung gegen die Bewegungsrichtung)
            var model = new PneumaticCylinderModel();
            double[] x = { 0.1, 0.0, 5.0e5, 1.2e5 };
            model.SetMode(PistonMode.Moving);
            double[] dx = model.Derivatives(0.0, x);

            double fP = 5.0e5 * 2.0e-3 - 1.2e5 * 1.8e-3; // 784 N
            Assert.AreEqual((fP - 40.0) / 2.5, dx[1], 1e-9);

            x[1] = 1.0; // in Bewegung: zusätzlich Dämpfung d·v
            dx = model.Derivatives(0.0, x);
            Assert.AreEqual((fP - 20.0 * 1.0 - 40.0) / 2.5, dx[1], 1e-9);
        }

        // ------------------------------------------------------------------ A.2 Anschläge und Bisektion

        [TestMethod]
        public void TestBisectionHitsStopsWithinTolerance()
        {
            var sim = new CylinderSimulation();
            sim.Advance(3.0);

            var impacts = Impacts(sim);
            Assert.IsTrue(impacts.Count >= 10, $"Zu wenige Anschlagstöße: {impacts.Count}");
            foreach (var e in impacts)
            {
                Assert.IsTrue(e.Residual < 1e-6, $"|z(t*)| = {e.Residual:E2} m bei t = {e.Time:F4} s");
            }
            Assert.IsTrue(sim.MaxOvershoot < 1e-6, $"Anschlag überschritten um {sim.MaxOvershoot * 1000:F4} mm");
            Assert.IsTrue(sim.Trace.All(p => p.X >= -1e-6 && p.X <= 0.3 + 1e-6), "Kolbenposition außerhalb [0, L]");
        }

        [TestMethod]
        public void TestImpactEnergyRatioEqualsRestitutionSquared()
        {
            var sim = new CylinderSimulation();
            sim.Advance(1.5);
            double e = sim.Parameters.Restitution;

            foreach (var impact in Impacts(sim))
            {
                Assert.AreEqual(e * e, impact.EnergyRatio, 1e-12, $"E+/E- bei t = {impact.Time:F4} s");
                Assert.IsTrue(Math.Sign(impact.VelocityAfter) == -Math.Sign(impact.VelocityBefore), "Kein Richtungswechsel");
            }
        }

        [TestMethod]
        public void TestStressFivefoldPressureNoTunneling()
        {
            // Leitfrage 1: fünffacher Versorgungsdruck (30 bar) -> deutlich höhere Aufprallgeschwindigkeit
            var sim = new CylinderSimulation(new CylinderParameters().WithSupplyFactor(5.0));
            sim.Advance(3.0);

            double vMax = Impacts(sim).Max(i => Math.Abs(i.VelocityBefore));
            Assert.IsTrue(vMax > 20.0, $"Stresstest zu schwach: v_max = {vMax:F2} m/s");
            Assert.IsTrue(sim.MaxOvershoot < 1e-6, $"Tunneling/Penetration: {sim.MaxOvershoot * 1000:F4} mm");
            Assert.IsTrue(sim.Plc.CycleCount >= 3, "Schrittkette läuft im Stresstest nicht durch");
        }

        [TestMethod]
        public void TestReleaseExactlyAtStaticFriction()
        {
            // Losbrechen als Zero-Crossing z_los = F_Haft - F_weg: per Bisektion exakt bei F_weg = 80 N
            var p = new CylinderParameters();
            var model = new PneumaticCylinderModel(p);
            double[] x = model.InitialState();
            model.Valve = ValvePosition.Ausfahren;
            var solver = new HybridSolver();
            var events = new List<HybridEvent>();

            double t = 0.0, dt = 0.003;
            double[] xBeforeStep = x;
            while (model.Mode == PistonMode.AtStopLeft && t < 1.0)
            {
                xBeforeStep = x;
                x = solver.Step(model, t, x, dt, events);
                t += dt;
            }

            var release = events.First(e => e.Kind == HybridEventKind.Release);
            Assert.IsTrue(release.Residual < 1e-6, $"Residuum Losbrechkraft {release.Residual:E2} N");

            // Analytisch: F(t) = p1·A1 - p2·A2 mit PT1-Drücken -> F(t*) = F_Haft
            double tau = p.PressureTimeConstant, dp = p.SupplyPressure - p.AmbientPressure;
            Func<double, double> force = tt =>
                (p.SupplyPressure - dp * Math.Exp(-tt / tau)) * p.AreaPiston - (p.AmbientPressure + dp * Math.Exp(-tt / tau)) * p.AreaRod;
            Assert.AreEqual(p.StaticFriction, force(release.Time), 0.5, "Losbrechen nicht bei F_Haft");
        }

        // ------------------------------------------------------------------ Zeno-Schutz

        [TestMethod]
        public void TestZenoProtectionEndsBouncingWithinFewImpacts()
        {
            var sim = new CylinderSimulation();
            sim.Advance(3.0);

            // Jede Endlagen-Ankunft endet in Haftung, und zwar nach wenigen Stößen
            var sticks = sim.Events.Where(e => e.Kind == HybridEventKind.Stick).ToList();
            Assert.IsTrue(sticks.Count >= 8, $"Zu wenige Haft-Übergänge: {sticks.Count}");

            int bounces = 0;
            foreach (var e in sim.Events)
            {
                if (e.Kind == HybridEventKind.Impact) bounces++;
                if (e.Kind == HybridEventKind.Stick) { Assert.IsTrue(bounces <= 8, $"{bounces} Stöße vor der Haftung"); bounces = 0; }
                if (e.Kind == HybridEventKind.Release) bounces = 0;
            }
            Assert.IsTrue(sim.Solver.MaxEventsInOneStep <= 5, $"{sim.Solver.MaxEventsInOneStep} Events in einem Schritt");
        }

        [TestMethod]
        public void TestSlowImpactSticksImmediately()
        {
            // Zeno-Schutz 1: |v-| < eps_v -> kein Stoß, sofort Haftung
            var model = new PneumaticCylinderModel();
            model.SetMode(PistonMode.Moving);
            double[] x = { 0.3, 0.010, 6e5, 1e5 };
            var ev = model.HandleEvent(PneumaticCylinderModel.IndexRight, 1.0, x, 0.0);

            Assert.AreEqual(HybridEventKind.Stick, ev.Kind);
            Assert.AreEqual(PistonMode.AtStopRight, model.Mode);
            Assert.AreEqual(0.0, x[1], 0.0);
        }

        // ------------------------------------------------------------------ A.3 SPS-Takt (DiscreteSampleTime)

        [TestMethod]
        public void TestPlcSampleTimeExactWithClamping()
        {
            // dt = 3 ms ist kein Teiler von T_SPS = 10 ms -> ohne Klemmung würde der Takt jittern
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
        public void TestPlcSampleTimeJittersWithoutClamping()
        {
            var sim = new CylinderSimulation(solverStep: 0.003, plcPeriod: 0.01) { ClampSampleTime = false };
            sim.Advance(2.0);
            Assert.IsTrue(sim.MaxSampleTimeError > 1e-3, $"Ohne Klemmung erwarteter Jitter ~2 ms, gemessen {sim.MaxSampleTimeError * 1000:F3} ms");
        }

        [TestMethod]
        public void TestValveSwitchesOnlyOnPlcGrid()
        {
            var sim = new CylinderSimulation();
            sim.Advance(3.0);
            Assert.IsTrue(sim.ValveSwitches.Count >= 6);
            foreach (var (time, _) in sim.ValveSwitches)
            {
                double k = time / sim.PlcPeriod;
                Assert.AreEqual(Math.Round(k), k, 1e-6, $"Ventil schaltet bei t = {time:F6} s außerhalb des SPS-Rasters");
            }
        }

        // ------------------------------------------------------------------ A.4 Schrittkette

        [TestMethod]
        public void TestStepChainSequenceAndDwellTime()
        {
            var sim = new CylinderSimulation();
            sim.Advance(3.0);

            // Reihenfolge der Schritte (ohne Wiederholungen)
            var steps = new List<PlcStep>();
            foreach (var s in sim.PlcTrace)
                if (steps.Count == 0 || steps[^1] != s.Step) steps.Add(s.Step);
            var expected = new[] { PlcStep.VerweilenHinten, PlcStep.Ausfahren, PlcStep.VerweilenVorne, PlcStep.Einfahren, PlcStep.VerweilenHinten };
            CollectionAssertStartsWith(expected, steps.Skip(steps[0] == PlcStep.Grundstellung ? 1 : 0).ToList());

            // Verweilzeit: vom letzten Takt mit S1 = false bis zum Umschalten genau 20 Takte = 200 ms
            foreach (var (time, valve) in sim.ValveSwitches.Where(s => s.Valve == ValvePosition.Einfahren))
            {
                double lastNotS1 = sim.PlcTrace.Where(s => s.Time < time && !s.S1).Max(s => s.Time);
                Assert.AreEqual(0.200 + 0.01, time - lastNotS1, 1e-9, "Verweilzeit vorne ungleich 200 ms");
            }
            Assert.IsTrue(sim.Plc.CycleCount >= 3);
        }

        [TestMethod]
        public void TestCyclesAreRepeatable()
        {
            var sim = new CylinderSimulation();
            sim.Advance(5.0);
            var starts = sim.CycleStartTimes().ToList();
            Assert.IsTrue(starts.Count >= 5);
            var periods = starts.Zip(starts.Skip(1), (a, b) => b - a).ToList();
            foreach (var T in periods.Skip(1))
            {
                Assert.AreEqual(periods[1], T, 1e-9, "Zykluszeit schwankt (Takt-Drift?)");
            }
        }

        private static void CollectionAssertStartsWith(PlcStep[] expected, List<PlcStep> actual)
        {
            Assert.IsTrue(actual.Count >= expected.Length, "Schrittkette zu kurz durchlaufen");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], actual[i], $"Schritt {i}");
            }
        }
    }
}
