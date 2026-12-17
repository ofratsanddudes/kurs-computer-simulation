using DiscreteEventSimulation.TrackA.Analysis;
using DiscreteEventSimulation.TrackA.Models;
using DiscreteEventSimulation.TrackA.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiscreteEventSimulation.TrackA.Tests
{
    [TestClass]
    public class PlotDataTests
    {
        [TestMethod]
        public void Histogram_SumsTo100Percent_AndClampsOutliers()
        {
            var (centers, percent) = PlotData.Histogram(new[] { 0.1, 0.2, 1.4, 9.0, 50.0 }, maxValue: 2.0, bins: 4);
            Assert.AreEqual(0.25, centers[0], 1e-12);
            Assert.AreEqual(40.0, percent[0], 1e-12);   // 0,1 und 0,2
            Assert.AreEqual(20.0, percent[2], 1e-12);   // 1,4
            Assert.AreEqual(40.0, percent[3], 1e-12);   // 9 und 50 in letzter Klasse
            Assert.AreEqual(100.0, percent.Sum(), 1e-9);
        }

        [TestMethod]
        public void Steps_BuildsStaircase()
        {
            var (x, y) = PlotData.Steps(new[] { 1.0, 3.0 }, new[] { 2.0, 1.0 }, 5.0);
            CollectionEqual(new[] { 0.0, 1.0, 1.0, 3.0, 3.0, 5.0 }, x);
            CollectionEqual(new[] { 0.0, 0.0, 2.0, 2.0, 1.0, 1.0 }, y);
        }

        [TestMethod]
        public void KpiTable_HasAllRows_AndLittleProofMentionsBothRates()
        {
            var r = PaintShopSimulation.Run(new PaintShopConfig { Duration = 2000, TraceUntil = 100 }, 3);
            var rows = KpiTable.Build(r);
            Assert.AreEqual(14, rows.Count);
            Assert.IsTrue(r.Trace.Count > 0 && r.Trace.All(p => p.Time <= 100 && p.InQueue <= 25 && p.BusyCabins <= 3));
            string text = KpiTable.LittleProof(r);
            Assert.IsTrue(text.Contains("λ_eff·W̄") && text.Contains("naiv"));
        }

        private static void CollectionEqual(double[] expected, double[] actual)
        {
            Assert.AreEqual(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], actual[i], 1e-12);
        }
    }
}
