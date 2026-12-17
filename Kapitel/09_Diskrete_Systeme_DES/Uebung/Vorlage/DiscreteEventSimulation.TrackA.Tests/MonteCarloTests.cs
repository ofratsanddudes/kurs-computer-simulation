using DiscreteEventSimulation.TrackA.Analysis;
using DiscreteEventSimulation.TrackA.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiscreteEventSimulation.TrackA.Tests
{
    [TestClass]
    public class MonteCarloTests
    {
        [TestMethod]
        public void ConfidenceInterval_MatchesHandCalculation()
        {
            // Werte 1..5: x̄ = 3, s = √2,5 = 1,5811, SE = s/√5 = 0,7071, Halbbreite = 1,96·SE = 1,3859
            var ci = ConfidenceInterval.From(new double[] { 1, 2, 3, 4, 5 });
            Assert.AreEqual(3.0, ci.Mean, 1e-12);
            Assert.AreEqual(Math.Sqrt(2.5), ci.StdDev, 1e-12);
            Assert.AreEqual(Math.Sqrt(0.5), ci.StandardError, 1e-12);
            Assert.AreEqual(1.96 * Math.Sqrt(0.5), ci.HalfWidth, 1e-12);
        }

        [TestMethod]
        public void ParallelRun_IsReproducible_AndEqualsSequential()
        {
            var cfg = new PaintShopConfig { Duration = 1000 };
            var p1 = MonteCarlo.Run(cfg, 16, parallel: true);
            var p2 = MonteCarlo.Run(cfg, 16, parallel: true);
            var seq = MonteCarlo.Run(cfg, 16, parallel: false);
            for (int r = 0; r < 16; r++)
            {
                Assert.AreEqual(42 + r * 104729, p1.Seeds[r]);
                Assert.AreEqual(seq.MeanW[r], p1.MeanW[r]);   // bitgleich, egal welcher Thread rechnet
                Assert.AreEqual(p1.MeanW[r], p2.MeanW[r]);
            }
            Assert.AreEqual(16, p1.MeanW.Distinct().Count());   // alle Läufe verschieden
        }

        [TestMethod]
        public void HundredReplications_ConfidenceIntervalCoversAnalyticW()
        {
            // Aufgabenblatt A.4: 100 Replikationen à 5000 h
            var mc = MonteCarlo.Run(new PaintShopConfig { Duration = 5000 }, 100);
            var ana = MmckAnalytics.Compute(4.0, 1.5, 3, 25);
            var ci = mc.W;

            Assert.AreEqual(100, ci.Count);
            Assert.IsTrue(ci.Contains(ana.MeanSystemTime),
                $"W_ana = {ana.MeanSystemTime:F4} nicht in [{ci.Lower:F4}, {ci.Upper:F4}]");
            Assert.IsTrue(ci.HalfWidth < 0.05, $"CI zu breit: ±{ci.HalfWidth:F4} h");
            Assert.IsTrue(mc.LittleError.Max() < 0.01, "Little muss in jeder Replikation < 1 % stimmen");
            Assert.IsTrue(mc.WExpress.Upper < mc.WStandard.Lower, "Express-CI muss klar unter Standard-CI liegen");
        }
    }
}
