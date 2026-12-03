using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TrussFemSolver.TrackA.Analysis;
using TrussFemSolver.TrackA.Rendering;

namespace TrussFemSolver.TrackA.Tests
{
    [TestClass]
    public class ChartTests
    {
        [TestMethod]
        public void ChartScale_NiceSteps_And_Ticks()
        {
            Assert.AreEqual(20.0, ChartScale.NiceStep(100.0, 5), 1e-12);
            Assert.AreEqual(5.0, ChartScale.NiceStep(24.0, 8), 1e-12);
            Assert.AreEqual(0.25, ChartScale.NiceStep(1.2, 5), 1e-12);

            Assert.AreEqual(25.0, ChartScale.NiceMax(20.08), 1e-12, "aufrunden auf den nächsten Tick");
            Assert.AreEqual(1.25, ChartScale.NiceMax(1.2), 1e-12);

            var ticks = ChartScale.Ticks(0.0, 1.25, 0.25);
            Assert.AreEqual(6, ticks.Count);
            Assert.IsTrue(1.0 / ticks[0] > 0.0, "erster Tick muss +0 sein, nicht -0 (sonst Beschriftung \"-0\")");
            Assert.AreEqual(1.25, ticks.Last(), 1e-12);
        }

        [TestMethod]
        public void LoadPathCurve_SamePositionReplaces_PointsSortedByX()
        {
            var curve = new LoadPathCurve("F = 50 kN");
            curve.Add(12.0, 18.0, 0.5);
            curve.Add(3.0, 6.0, 0.2);
            curve.Add(12.0, 18.6, 0.52); // Slider zurückgeschoben: ersetzt, kein doppelter Punkt

            Assert.AreEqual(2, curve.Count);
            Assert.AreEqual(3.0, curve.Points[0].X, 1e-12);
            Assert.AreEqual(18.6, curve.Points[1].DeflectionMm, 1e-12);
        }

        [TestMethod]
        public void LoadPathCurve_Snapshot_IsIndependentCopy()
        {
            var curve = new LoadPathCurve("aktuell");
            curve.Add(0.0, 1.0, 0.1);
            var frozen = curve.Snapshot("50 kN");

            curve.Clear();
            Assert.AreEqual(0, curve.Count);
            Assert.AreEqual(1, frozen.Count, "Momentaufnahme bleibt erhalten");
            Assert.AreEqual("50 kN", frozen.Label);
        }

        [TestMethod]
        public void LoadPathCurve_FromSweep_PeaksAtMidSpan()
        {
            var crane = PortalCrane.CreateDefault();
            var curve = new LoadPathCurve("F = 50 kN");
            foreach (var st in CraneAnalysis.Sweep(crane, 50_000.0, 0.5)) curve.Add(st);

            var peak = curve.Points.OrderByDescending(p => p.DeflectionMm).First();
            Assert.AreEqual(49, curve.Count);
            Assert.AreEqual(12.0, peak.X, 1e-9);
            Assert.AreEqual(18.59, peak.DeflectionMm, 0.01);
            Assert.AreEqual(0.522, curve.Points.Max(p => p.Utilization), 1e-3);
        }
    }
}
