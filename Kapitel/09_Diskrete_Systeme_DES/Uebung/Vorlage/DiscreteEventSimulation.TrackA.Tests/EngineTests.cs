using DiscreteEventSimulation.TrackA.Engine;
using DiscreteEventSimulation.TrackA.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DiscreteEventSimulation.TrackA.Tests
{
    [TestClass]
    public class EngineTests
    {
        [TestMethod]
        public void FutureEventList_DequeuesInChronologicalOrder()
        {
            var fel = new FutureEventList();
            var rnd = new System.Random(1);
            for (int i = 0; i < 10_000; i++)
                fel.Schedule(new SimEvent(EventKind.Arrival, rnd.NextDouble() * 1000.0));

            double previous = double.NegativeInfinity;
            while (!fel.IsEmpty)
            {
                var ev = fel.Next();
                Assert.IsTrue(ev.Time >= previous, $"Chronologie verletzt: {ev.Time} < {previous}");
                previous = ev.Time;
            }
        }

        [TestMethod]
        public void Inversion_MatchesHandCalculation()
        {
            // τ = −ln(1 − U) / λ
            Assert.AreEqual(0.0, ExponentialSampler.Inverse(0.0, 4.0), 1e-15);               // U = 0 -> 0, kein ln(0)
            Assert.AreEqual(Math.Log(2.0) / 4.0, ExponentialSampler.Inverse(0.5, 4.0), 1e-15); // Median = ln2/λ
            Assert.AreEqual(Math.Log(10.0) / 1.5, ExponentialSampler.Inverse(0.9, 1.5), 1e-12);
            Assert.IsTrue(double.IsFinite(ExponentialSampler.Inverse(Math.BitDecrement(1.0), 1.0)));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => ExponentialSampler.Inverse(1.0, 1.0));
        }

        [TestMethod]
        public void Inversion_HasExponentialMeanAndVariance()
        {
            var rnd = new System.Random(12345);
            double rate = 1.5;
            int n = 200_000;
            double sum = 0, sumSq = 0;
            for (int i = 0; i < n; i++)
            {
                double x = ExponentialSampler.Sample(rnd, rate);
                sum += x;
                sumSq += x * x;
            }
            double mean = sum / n;
            double variance = sumSq / n - mean * mean;

            Assert.AreEqual(1.0 / rate, mean, 0.01 / rate);                  // E = 1/μ = 0,667 h
            Assert.AreEqual(1.0 / (rate * rate), variance, 0.03 / (rate * rate)); // Var = 1/μ²
        }

        [TestMethod]
        public void PriorityBuffer_ExpressOvertakesStandard_FifoWithinClass()
        {
            var buffer = new PriorityBuffer(10);
            var s1 = new CarBody(1, OrderClass.Standard, 0.1);
            var s2 = new CarBody(2, OrderClass.Standard, 0.2);
            var e1 = new CarBody(3, OrderClass.Express, 0.3);
            var s3 = new CarBody(4, OrderClass.Standard, 0.4);
            var e2 = new CarBody(5, OrderClass.Express, 0.5);
            foreach (var b in new[] { s1, s2, e1, s3, e2 }) Assert.IsTrue(buffer.TryEnqueue(b));

            Assert.AreEqual(2, buffer.CountExpress);
            Assert.AreEqual(3, buffer.CountStandard);

            var order = new List<long>();
            while (buffer.Count > 0) order.Add(buffer.Dequeue().Id);
            CollectionAssertEqual(new long[] { 3, 5, 1, 2, 4 }, order);   // E1, E2, S1, S2, S3
            Assert.AreEqual(0, buffer.CountExpress);
        }

        [TestMethod]
        public void PriorityBuffer_RejectsWhenFull_EvenForExpress()
        {
            var buffer = new PriorityBuffer(2);
            Assert.IsTrue(buffer.TryEnqueue(new CarBody(1, OrderClass.Standard, 0)));
            Assert.IsTrue(buffer.TryEnqueue(new CarBody(2, OrderClass.Standard, 0)));
            Assert.IsTrue(buffer.IsFull);
            // Priorität gilt nur für die Reihenfolge, nicht für den Platz: kein Verdrängen
            Assert.IsFalse(buffer.TryEnqueue(new CarBody(3, OrderClass.Express, 0)));
            Assert.AreEqual(2, buffer.Count);
        }

        private static void CollectionAssertEqual(IReadOnlyList<long> expected, IReadOnlyList<long> actual)
        {
            Assert.AreEqual(expected.Count, actual.Count);
            for (int i = 0; i < expected.Count; i++)
                Assert.AreEqual(expected[i], actual[i], $"Position {i}");
        }
    }
}
