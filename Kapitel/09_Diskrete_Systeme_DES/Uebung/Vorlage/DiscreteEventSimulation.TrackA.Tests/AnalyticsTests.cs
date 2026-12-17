using DiscreteEventSimulation.TrackA.Analysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiscreteEventSimulation.TrackA.Tests
{
    [TestClass]
    public class AnalyticsTests
    {
        [TestMethod]
        public void Mm1K_MatchesClosedForm()
        {
            // M/M/1 mit Puffer 10 -> N = 11 Plätze: P_Block = (1−ρ)ρ^N / (1−ρ^(N+1))
            double rho = 0.8;
            int n = 11;
            double expected = (1 - rho) * Math.Pow(rho, n) / (1 - Math.Pow(rho, n + 1));
            var v = MmckAnalytics.Compute(4.0, 5.0, 1, 10);
            Assert.AreEqual(expected, v.BlockingProbability, 1e-12);
            Assert.AreEqual(0.018448, v.BlockingProbability, 1e-6);
        }

        [TestMethod]
        public void ZeroBuffer_GivesErlangB()
        {
            // c = 3, K = 0: Verlustsystem M/M/3/3, B = (a³/3!) / Σ a^k/k!
            double a = 4.0 / 1.5;
            double erlangB = Math.Pow(a, 3) / 6 / (1 + a + a * a / 2 + Math.Pow(a, 3) / 6);
            var v = MmckAnalytics.Compute(4.0, 1.5, 3, 0);
            Assert.AreEqual(erlangB, v.BlockingProbability, 1e-12);
            Assert.AreEqual(0.0, v.MeanInQueue, 1e-12);
            Assert.AreEqual(1.0 / 1.5, v.MeanSystemTime, 1e-12);   // ohne Warten: W = 1/μ
        }

        [TestMethod]
        public void LargeBuffer_ApproachesMmcErlangC()
        {
            // K -> ∞: L_q = C·ρ/(1−ρ)
            double lambda = 4.0, mu = 1.5;
            int c = 3;
            double rho = lambda / (c * mu);
            double lqInfinite = MmckAnalytics.ErlangC(lambda, mu, c) * rho / (1 - rho);
            var v = MmckAnalytics.Compute(lambda, mu, c, 2000);
            Assert.AreEqual(lqInfinite, v.MeanInQueue, 1e-9);
            Assert.AreEqual(0.7975, MmckAnalytics.ErlangC(lambda, mu, c), 1e-4);
        }

        [TestMethod]
        public void TrackAReferenceValues()
        {
            var v = MmckAnalytics.Compute(4.0, 1.5, 3, 25);
            Assert.AreEqual(0.004844, v.BlockingProbability, 1e-6);
            Assert.AreEqual(7.9635, v.MeanInSystem, 1e-4);
            Assert.AreEqual(5.3098, v.MeanInQueue, 1e-4);
            Assert.AreEqual(2.0006, v.MeanSystemTime, 1e-4);
            Assert.AreEqual(v.MeanInSystem - v.MeanInQueue, v.EffectiveArrivalRate / 1.5, 1e-12); // belegte Kabinen = λ_eff/μ
        }
    }
}
