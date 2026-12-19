using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultithreadingBenchmark.TrackB.Benchmarks;
using MultithreadingBenchmark.TrackB.Simulation;

namespace MultithreadingBenchmark.TrackB.Tests
{
    [TestClass]
    public class SwarmTests
    {
        private const double Dt = 0.016;

        [TestMethod]
        public void SequentialAndParallel_ProduceIdenticalStates()
        {
            // Double-Buffering: Ergebnis darf nicht von der Thread-Anzahl abhängen.
            // Rauschen aus, sonst sind die Läufe absichtlich verschieden (Kopplung bleibt aktiv).
            var seq = new SwarmSimulation(5_000, seed: 7) { JitterAcceleration = 0.0 };
            var par = new SwarmSimulation(5_000, seed: 7) { JitterAcceleration = 0.0 };

            for (int k = 0; k < 30; k++)
            {
                seq.Step(Dt, 1);
                par.Step(Dt, 4);
            }

            for (int i = 0; i < seq.Count; i++)
            {
                Assert.AreEqual(seq.StateCurrent[i].X, par.StateCurrent[i].X, 1e-12, $"Agent {i}: X");
                Assert.AreEqual(seq.StateCurrent[i].Y, par.StateCurrent[i].Y, 1e-12, $"Agent {i}: Y");
                Assert.AreEqual(seq.StateCurrent[i].Vx, par.StateCurrent[i].Vx, 1e-12, $"Agent {i}: Vx");
                Assert.AreEqual(seq.StateCurrent[i].Vy, par.StateCurrent[i].Vy, 1e-12, $"Agent {i}: Vy");
            }
        }

        [TestMethod]
        public void Step_SwapsBuffersAndLeavesReadBufferUntouched()
        {
            var sim = new SwarmSimulation(2_000, seed: 3);
            Agent[] before = sim.StateCurrent;
            Agent[] writeBuffer = sim.StateNext;
            Agent[] snapshot = (Agent[])before.Clone();

            sim.Step(Dt, 4);

            Assert.AreSame(writeBuffer, sim.StateCurrent, "Neuer Zustand muss im bisherigen Schreibpuffer liegen.");
            Assert.AreSame(before, sim.StateNext, "Alter Lesepuffer wird zum neuen Schreibpuffer.");
            for (int i = 0; i < snapshot.Length; i++)
            {
                Assert.AreEqual(snapshot[i].X, before[i].X, 0.0, "Lesepuffer wurde während des Schritts verändert!");
                Assert.AreEqual(snapshot[i].Y, before[i].Y, 0.0, "Lesepuffer wurde während des Schritts verändert!");
            }
        }

        [TestMethod]
        public void SpeedLimit_IsRespectedForAllAgents()
        {
            var sim = new SwarmSimulation(5_000, seed: 11);
            for (int k = 0; k < 60; k++) sim.Step(Dt, 4);

            foreach (var a in sim.StateCurrent)
            {
                double v = Math.Sqrt(a.Vx * a.Vx + a.Vy * a.Vy);
                Assert.IsTrue(v <= sim.MaxSpeed(a.Type) + 1e-9, $"|v| = {v} > v_max");
            }
        }

        [TestMethod]
        public void Agents_StayInsideWorldAndOutsideObstacles()
        {
            var sim = new SwarmSimulation(5_000, seed: 5);
            sim.SetTarget(280, 280); // Ziel liegt im Hindernis -> Agenten drücken dagegen
            for (int k = 0; k < 120; k++) sim.Step(Dt, 4);

            foreach (var a in sim.StateCurrent)
            {
                Assert.IsTrue(a.X >= 0 && a.X <= SwarmSimulation.WorldSize, $"X = {a.X}");
                Assert.IsTrue(a.Y >= 0 && a.Y <= SwarmSimulation.WorldSize, $"Y = {a.Y}");
                foreach (var o in sim.Obstacles)
                {
                    double d = Math.Sqrt((a.X - o.X) * (a.X - o.X) + (a.Y - o.Y) * (a.Y - o.Y));
                    Assert.IsTrue(d >= o.R - 1e-9, $"Agent im Hindernis (d = {d}, R = {o.R})");
                }
            }
        }

        [TestMethod]
        public void SpatialGrid_ContainsEveryAgentExactlyOnce()
        {
            var sim = new SwarmSimulation(3_000, seed: 9);
            sim.Step(Dt, 2);
            sim.BuildGrid();

            var seen = new bool[sim.Count];
            foreach (int j in sim.GridAgents)
            {
                Assert.IsFalse(seen[j], $"Agent {j} doppelt im Grid");
                seen[j] = true;
            }
            Assert.IsTrue(seen.All(x => x));
        }

        [TestMethod]
        public void Agent_MovesTowardsTarget()
        {
            var sim = new SwarmSimulation(1, obstacles: Array.Empty<CircleObstacle>()) { JitterAcceleration = 0.0 };
            sim.StateCurrent[0] = new Agent(100, 500, 0, 0, AgentType.Walker);
            sim.SetTarget(900, 500);

            double d0 = 800.0;
            for (int k = 0; k < 60; k++) sim.Step(Dt, 1);
            var a = sim.StateCurrent[0];
            double d1 = Math.Sqrt((900 - a.X) * (900 - a.X) + (500 - a.Y) * (500 - a.Y));

            Assert.IsTrue(d1 < d0 - 10, $"Abstand zum Ziel nicht verringert: {d1}");
        }

        [TestMethod]
        public void Jitter_IsBoundedAndRandom()
        {
            // Nur Rauschen aktiv: |Δv| je Achse <= a_jitter * dt, und zwei Läufe unterscheiden sich
            var sim = new SwarmSimulation(2_000, obstacles: Array.Empty<CircleObstacle>())
            {
                AttractionGain = 0, SwirlGain = 0, RepulsionGain = 0, Damping = 0, CouplingFactor = 0,
                JitterAcceleration = 50.0
            };
            Agent[] before = (Agent[])sim.StateCurrent.Clone();
            sim.Step(Dt, 4);

            double bound = 50.0 * Dt + 1e-12;
            bool anyChange = false;
            for (int i = 0; i < before.Length; i++)
            {
                // Agenten am Kartenrand ausnehmen (dort dreht die Reflexion die Geschwindigkeit um)
                if (before[i].X < 10 || before[i].X > 990 || before[i].Y < 10 || before[i].Y > 990) continue;

                double dvx = sim.StateCurrent[i].Vx - before[i].Vx;
                double dvy = sim.StateCurrent[i].Vy - before[i].Vy;
                Assert.IsTrue(Math.Abs(dvx) <= bound && Math.Abs(dvy) <= bound, $"Agent {i}: Rauschen zu groß");
                if (dvx != 0.0 || dvy != 0.0) anyChange = true;
            }
            Assert.IsTrue(anyChange, "Rauschen hat nichts bewirkt");
        }

        [TestMethod]
        public void Coupling_UsesOldNeighborVelocity()
        {
            // Zwei weit entfernte Agenten, nur Kopplung aktiv:
            // v0' = 0 + 0,05 * (10 - 0) = 0,5   und   v1' = 10 + 0,05 * (0 - 10) = 9,5
            // Beide nutzen die alten Werte aus StateCurrent -> Double-Buffering wirkt.
            var sim = new SwarmSimulation(2, obstacles: Array.Empty<CircleObstacle>())
            {
                AttractionGain = 0, SwirlGain = 0, RepulsionGain = 0, Damping = 0, JitterAcceleration = 0
            };
            sim.StateCurrent[0] = new Agent(200, 500, 0, 0, AgentType.Walker);
            sim.StateCurrent[1] = new Agent(800, 500, 10, 0, AgentType.Walker);

            sim.Step(Dt, 2);

            Assert.AreEqual(0.5, sim.StateCurrent[0].Vx, 1e-12);
            Assert.AreEqual(9.5, sim.StateCurrent[1].Vx, 1e-12);
        }

        [TestMethod]
        public void CancelledToken_ThrowsAndKeepsState()
        {
            var sim = new SwarmSimulation(2_000);
            Agent[] before = sim.StateCurrent;
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.ThrowsException<OperationCanceledException>(() => sim.Step(Dt, 4, cts.Token));
            Assert.ThrowsException<OperationCanceledException>(() => sim.Step(Dt, 1, cts.Token));
            Assert.AreSame(before, sim.StateCurrent);
            Assert.AreEqual(0, sim.StepCount);
        }

        [TestMethod]
        public void Amdahl_GoldenReference()
        {
            // S(4) = 1 / (0,25 + 0,75/4) = 1 / 0,4375 = 2,285714
            double s = Amdahl.Speedup(4, 0.25);
            Assert.AreEqual(2.285714, s, 1e-6);
            Assert.AreEqual(0.25, Amdahl.SerialFraction(s, 4), 1e-6);
            Assert.AreEqual(4.0, Amdahl.Speedup(4, 0.0), 1e-12);
            Assert.AreEqual(1.0, Amdahl.Speedup(8, 1.0), 1e-12);
        }

        [TestMethod]
        public void ScalingSeries_StartsWithSequentialBaseline()
        {
            var results = SwarmBenchmark.RunScalingSeries(2_000, steps: 3, dt: Dt, threadCounts: new[] { 2, 4 }, warmupSteps: 1);

            Assert.AreEqual(3, results.Count);
            Assert.AreEqual(1, results[0].Threads);
            Assert.AreEqual(1.0, results[0].Speedup, 1e-12);
            Assert.AreEqual(1.0, results[0].Efficiency, 1e-12);
            Assert.IsTrue(results.All(r => r.ElapsedMilliseconds > 0));
        }

        [TestMethod]
        public void DefaultThreadCounts_ArePowersOfTwoPlusMax()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 8 }, SwarmBenchmark.DefaultThreadCounts(8));
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 8, 12 }, SwarmBenchmark.DefaultThreadCounts(12));
        }
    }
}
