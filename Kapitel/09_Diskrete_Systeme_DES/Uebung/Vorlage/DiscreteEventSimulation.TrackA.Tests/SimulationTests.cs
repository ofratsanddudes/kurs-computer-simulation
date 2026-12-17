using DiscreteEventSimulation.TrackA.Analysis;
using DiscreteEventSimulation.TrackA.Models;
using DiscreteEventSimulation.TrackA.Simulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiscreteEventSimulation.TrackA.Tests
{
    [TestClass]
    public class SimulationTests
    {
        // Standardlauf laut Aufgabenblatt (T_max = 50 000 h), einmal für alle Tests berechnet
        private static readonly Lazy<PaintShopResult> Main = new(() => PaintShopSimulation.Run(new PaintShopConfig(), 42));
        private static readonly MmckValues Ana = MmckAnalytics.Compute(4.0, 1.5, 3, 25);

        [TestMethod]
        public void MatchesMmckAnalytics()
        {
            // Priorität ändert nur die Reihenfolge, nicht die Anzahl im System -> Gesamtwerte = M/M/3/25
            var r = Main.Value.Total;
            Assert.AreEqual(Ana.BlockingProbability, r.BlockingProbability, 0.0025);
            Assert.AreEqual(Ana.EffectiveArrivalRate, r.EffectiveArrivalRate, 0.02);
            Assert.AreEqual(Ana.MeanInSystem, r.MeanInSystem, 0.05 * Ana.MeanInSystem);
            Assert.AreEqual(Ana.MeanSystemTime, r.MeanSystemTime, 0.05 * Ana.MeanSystemTime);
            foreach (double u in Main.Value.CabinUtilization) Assert.IsTrue(u > 0.8 && u < 0.95, $"Kabinenauslastung {u}");
            Assert.AreEqual(Ana.CabinUtilization, Main.Value.CabinUtilization.Average(), 0.01);
        }

        [TestMethod]
        public void LittlesLaw_HoldsWithEffectiveRate_Below1Percent()
        {
            var r = Main.Value;
            foreach (var s in new[] { r.Total, r.Express, r.Standard })
            {
                Assert.IsTrue(s.LittleErrorSystem < 0.01, $"L = λ_eff·W verletzt: {s.LittleErrorSystem:P3}");
                Assert.IsTrue(s.LittleErrorQueue < 0.01, $"L_q = λ_eff·W_q verletzt: {s.LittleErrorQueue:P3}");
            }
            // λ_eff aus N_served/T stimmt mit λ(1 − P_Block) überein
            Assert.AreEqual(4.0 * (1 - r.Total.BlockingProbability), r.Total.EffectiveArrivalRate, 0.01);
        }

        [TestMethod]
        public void NaiveGrossRate_ErrsByBlockingRatio_InOverload()
        {
            // λ = 6 > c·μ = 4,5: jede vierte Karosserie wird abgewiesen
            var r = PaintShopSimulation.Run(new PaintShopConfig { ArrivalRate = 6.0, KeepBodies = false }, 7);
            double pb = r.Total.BlockingProbability;
            Assert.IsTrue(pb > 0.2, $"P_Block = {pb:P2}");
            Assert.IsTrue(r.Total.LittleErrorSystem < 0.01, "mit λ_eff muss Little auch in Überlast stimmen");
            // |L − λW|/L = λ/λ_eff − 1 = P_Block/(1 − P_Block)
            Assert.AreEqual(pb / (1 - pb), r.LittleErrorNaive, 0.01);
            Assert.IsTrue(r.LittleErrorNaive > 0.25);
        }

        [TestMethod]
        public void BufferNeverExceedsK_AndIsReached()
        {
            Assert.AreEqual(25, Main.Value.MaxQueueObserved);   // Grenze wird erreicht, aber nie überschritten
            Assert.IsTrue(Main.Value.Total.Rejected > 0);
        }

        [TestMethod]
        public void ZeroBuffer_SimulationReproducesErlangB()
        {
            var cfg = new PaintShopConfig { BufferCapacity = 0, Duration = 20_000, KeepBodies = true };
            var r = PaintShopSimulation.Run(cfg, 11);
            double erlangB = MmckAnalytics.Compute(4.0, 1.5, 3, 0).BlockingProbability;   // 0,3044
            Assert.AreEqual(erlangB, r.Total.BlockingProbability, 0.01);
            Assert.AreEqual(0.0, r.Total.MaxWaitTime, 1e-12);   // ohne Puffer wartet niemand
        }

        [TestMethod]
        public void NonPreemptive_ServiceIsNeverInterrupted_AndCabinsNeverOverbooked()
        {
            var bodies = Main.Value.Bodies;
            foreach (var b in bodies)
                Assert.AreEqual(b.ServiceDuration, b.DepartureTime - b.ServiceStartTime, 1e-9);

            // Je Kabine dürfen sich die Bearbeitungsintervalle nicht überlappen
            foreach (var cabin in bodies.GroupBy(b => b.Cabin))
            {
                Assert.IsTrue(cabin.Key >= 0 && cabin.Key < 3);
                double lastEnd = double.NegativeInfinity;
                foreach (var b in cabin.OrderBy(b => b.ServiceStartTime))
                {
                    Assert.IsTrue(b.ServiceStartTime >= lastEnd - 1e-9, $"Kabine {cabin.Key} doppelt belegt");
                    lastEnd = b.DepartureTime;
                }
            }
        }

        [TestMethod]
        public void Priority_FifoWithinClass_AndExpressNeverWaitsBehindStandard()
        {
            var bodies = Main.Value.Bodies;
            // FIFO innerhalb einer Klasse: wer früher kommt, startet nicht später
            foreach (var cls in bodies.GroupBy(b => b.Class))
            {
                double lastStart = double.NegativeInfinity;
                foreach (var b in cls.OrderBy(b => b.ArrivalTime))
                {
                    Assert.IsTrue(b.ServiceStartTime >= lastStart - 1e-9, $"FIFO in {cls.Key} verletzt");
                    lastStart = b.ServiceStartTime;
                }
            }

            // Startet ein Standard-Auftrag nach Wartezeit, darf zu diesem Zeitpunkt kein Express im Puffer gewartet haben
            var express = bodies.Where(b => b.Class == OrderClass.Express && b.WaitTime > 0)
                                .Select(b => (b.ArrivalTime, b.ServiceStartTime)).OrderBy(x => x.ArrivalTime).ToArray();
            var arrivalsE = express.Select(x => x.ArrivalTime).ToArray();
            foreach (var s in bodies.Where(b => b.Class == OrderClass.Standard && b.WaitTime > 0))
            {
                double t = s.ServiceStartTime;
                int idx = Array.BinarySearch(arrivalsE, t);
                if (idx < 0) idx = ~idx;
                for (int j = idx - 1; j >= 0 && j >= idx - 50; j--)   // Express, die vor t angekommen sind
                    Assert.IsFalse(express[j].ServiceStartTime > t + 1e-9,
                        $"Standard {s.Id} startet bei {t:F4}, obwohl ein Express seit {express[j].ArrivalTime:F4} wartet");
            }
        }

        [TestMethod]
        public void Priority_ExpressWaitsMuchLess_ConservationLawHolds()
        {
            var r = Main.Value;
            var (cobhamExpress, cobhamStandard) = MmckAnalytics.PriorityWaitTimes(4.0, 1.5, 3, 0.2);

            Assert.IsTrue(r.Express.MeanWaitTime < 0.2 * r.Standard.MeanWaitTime);
            Assert.AreEqual(cobhamExpress, r.Express.MeanWaitTime, 0.1 * cobhamExpress);   // Express kaum von K betroffen
            Assert.IsTrue(r.Standard.MeanWaitTime < cobhamStandard, "K = 25 schneidet die langen Standard-Wartezeiten ab");

            // Erhaltungssatz: der mit λ_eff gewichtete Mittelwert der Klassen = W_q gesamt
            double weighted = (r.Express.Served * r.Express.MeanWaitTime + r.Standard.Served * r.Standard.MeanWaitTime)
                              / r.Total.Served;
            Assert.AreEqual(r.Total.MeanWaitTime, weighted, 1e-9);
            Assert.AreEqual(Ana.MeanWaitTime, r.Total.MeanWaitTime, 0.05 * Ana.MeanWaitTime);
        }

        [TestMethod]
        public void SameSeed_GivesIdenticalRun()
        {
            var cfg = new PaintShopConfig { Duration = 2000, KeepBodies = false };
            var a = PaintShopSimulation.Run(cfg, 123);
            var b = PaintShopSimulation.Run(cfg, 123);
            var c = PaintShopSimulation.Run(cfg, 124);
            Assert.AreEqual(a.Total.MeanSystemTime, b.Total.MeanSystemTime);
            Assert.AreEqual(a.EventsProcessed, b.EventsProcessed);
            Assert.AreNotEqual(a.Total.MeanSystemTime, c.Total.MeanSystemTime);
        }

        [TestMethod]
        public void EventLoop_OnlyJumpsBetweenEvents()
        {
            // Pro Ankunft genau ein Arrival-Ereignis, pro bedienter Karosserie ein Departure-Ereignis.
            // Bei einer Zeitschritt-Schleife wäre die Zahl der Schritte T/Δt und unabhängig davon.
            var r = PaintShopSimulation.Run(new PaintShopConfig { Duration = 10_000, KeepBodies = false }, 5);
            long expected = r.Total.Arrived + r.Total.Served;
            Assert.IsTrue(Math.Abs(r.EventsProcessed - expected) <= 3 + 25,
                $"Ereignisse {r.EventsProcessed} vs Ankünfte + Abgänge {expected}");
        }
    }
}
