using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TrussFemSolver.TrackA.Analysis;
using TrussFemSolver.TrackA.Fem;
using TrussFemSolver.TrackA.Models;

namespace TrussFemSolver.TrackA.Tests
{
    [TestClass]
    public class CraneTests
    {
        private const double Span = 24.0;

        [TestMethod]
        public void TubeSection_80x5_GoldenReference()
        {
            var s = TubeSection.Tube80x5;
            Assert.AreEqual(1178.10e-6, s.Area, 0.01e-6, "A = pi/4 (80^2 - 70^2) mm^2");
            Assert.AreEqual(832031e-12, s.MomentOfInertia, 1e-12, "I = pi/64 (80^4 - 70^4) mm^4");
        }

        [TestMethod]
        public void EulerBucklingLoad_Tube80x5_L3m_Is191_6kN()
        {
            var n1 = new Node(0, 0, 0);
            var n2 = new Node(1, 3, 0);
            var bar = new TrussElement(1, n1, n2, 210e9, TubeSection.Tube80x5.Area);

            double nCrit = bar.ComputeEulerBucklingLoad(0.080, 0.005);
            Assert.AreEqual(191_600.0, nCrit, 100.0, "N_knick = pi^2 E I / L^2 = 191,6 kN");

            // Doppelte Länge -> ein Viertel der Knicklast
            var n3 = new Node(2, 6, 0);
            var longBar = new TrussElement(2, n1, n3, 210e9, TubeSection.Tube80x5.Area);
            Assert.AreEqual(nCrit / 4.0, longBar.ComputeEulerBucklingLoad(0.080, 0.005), 1e-6);
        }

        [TestMethod]
        public void DefaultCrane_Topology_IsStaticallyDeterminate()
        {
            var crane = PortalCrane.CreateDefault();
            var m = crane.Model;

            Assert.AreEqual(18, m.Nodes.Count);
            Assert.AreEqual(33, m.Elements.Count);
            Assert.AreEqual(3, m.FixedDofs.Count);
            Assert.AreEqual(2 * m.Nodes.Count, m.Elements.Count + m.FixedDofs.Count, "2N = M + r");
            Assert.AreEqual(9, crane.TrackNodes.Count);
            Assert.AreEqual(0.0, crane.TrackStart, 1e-12);
            Assert.AreEqual(Span, crane.TrackEnd, 1e-12);
        }

        [TestMethod]
        public void TrolleyLoad_IsDistributedByLeverRule()
        {
            var crane = PortalCrane.CreateDefault();

            // x = 13,5 m liegt mittig zwischen den Obergurtknoten bei 12 m und 15 m
            crane.ApplyTrolleyLoad(13.5, 50_000.0);
            var f = crane.Model.ExternalForces; // wird bei jedem ApplyTrolleyLoad neu angelegt
            Assert.AreEqual(-25_000.0, f[crane.TrackNodes[4].DofY], 1e-9);
            Assert.AreEqual(-25_000.0, f[crane.TrackNodes[5].DofY], 1e-9);
            Assert.AreEqual(-50_000.0, f.Sum(), 1e-9, "Summe der Knotenlasten = -F");

            // x = 13,0 m: 2/3 auf den linken, 1/3 auf den rechten Knoten
            crane.ApplyTrolleyLoad(13.0, 30_000.0);
            Assert.AreEqual(-20_000.0, crane.Model.ExternalForces[crane.TrackNodes[4].DofY], 1e-9);
            Assert.AreEqual(-10_000.0, crane.Model.ExternalForces[crane.TrackNodes[5].DofY], 1e-9);

            // Außerhalb der Laufbahn wird auf das Ende begrenzt
            crane.ApplyTrolleyLoad(99.0, 10_000.0);
            Assert.AreEqual(-10_000.0, crane.Model.ExternalForces[crane.TrackNodes[^1].DofY], 1e-9);
            Assert.AreEqual(-10_000.0, crane.Model.ExternalForces.Sum(), 1e-9, "alte Last muss gelöscht sein");
        }

        [TestMethod]
        public void NominalLoad_MidSpan_ChordForce100kN_AndSafe()
        {
            var crane = PortalCrane.CreateDefault();
            var st = CraneAnalysis.Evaluate(crane, 12.0, CraneAnalysis.NominalLoadN);

            // M = F L / 4 = 300 kNm, Gurtkraft = M / h = 100 kN
            Assert.AreEqual(-100_000.0, st.MaxCompression, 1e-3);
            Assert.AreEqual(100_000.0, st.MaxAbsForce, 1e-3);
            Assert.IsFalse(st.AnyBuckling, "Nennbetrieb 50 kN muss knicksicher sein");
            Assert.AreEqual(100.0 / 191.6, st.Critical!.Utilization, 1e-3);
        }

        [TestMethod]
        public void Overload_MidSpan_TriggersEulerBuckling()
        {
            var crane = PortalCrane.CreateDefault();
            var st = CraneAnalysis.Evaluate(crane, 12.0, CraneAnalysis.OverloadN);

            Assert.AreEqual(-200_000.0, st.MaxCompression, 1e-3);
            Assert.IsTrue(st.AnyBuckling, "Überlast 100 kN: |N| = 200 kN > N_knick = 191,6 kN");
            Assert.IsTrue(st.Critical!.Utilization > 1.0);
            Assert.IsTrue(st.Critical.NormalForce < 0.0, "Nur Druckstäbe knicken");
        }

        [TestMethod]
        public void Reactions_FollowLeverRule_ForEveryPosition()
        {
            var crane = PortalCrane.CreateDefault();
            int leftDofY = crane.Model.Nodes[0].DofY;
            int rightDofY = crane.Model.Nodes[8].DofY;
            const double F = 50_000.0;

            for (double x = 0.0; x <= Span; x += 1.0)
            {
                var st = CraneAnalysis.Evaluate(crane, x, F);
                Assert.AreEqual(F * (1.0 - x / Span), st.Solution.ReactionForces[leftDofY], 1e-6, $"A_y bei x = {x}");
                Assert.AreEqual(F * x / Span, st.Solution.ReactionForces[rightDofY], 1e-6, $"B_y bei x = {x}");
                Assert.AreEqual(0.0, st.Solution.ReactionForces[crane.Model.Nodes[0].DofX], 1e-6, "keine Horizontalreaktion");
            }
        }

        [TestMethod]
        public void Sweep_SatisfiesEquilibriumAtEveryIncrement()
        {
            var crane = PortalCrane.CreateDefault();
            foreach (double load in new[] { CraneAnalysis.NominalLoadN, CraneAnalysis.OverloadN, 150_000.0 })
            {
                var states = CraneAnalysis.Sweep(crane, load, 0.25);
                Assert.AreEqual(97, states.Count);
                foreach (var st in states)
                {
                    Assert.AreEqual(0.0, st.SumFx, 1e-8, $"ΣFx bei x = {st.Position}");
                    Assert.AreEqual(0.0, st.SumFy, 1e-8, $"ΣFy bei x = {st.Position}");
                    Assert.AreEqual(0.0, st.SumMoment, 1e-6, $"ΣM bei x = {st.Position}");
                    Assert.IsTrue(st.IsEquilibriumSatisfied);
                }
            }
        }

        [TestMethod]
        public void Deflection_IsMirrorSymmetric_AndMaximalAtMidSpan()
        {
            var crane = PortalCrane.CreateDefault();
            double mid = CraneAnalysis.Evaluate(crane, 12.0, 50_000.0).MinDeflectionY;

            for (double x = 0.0; x <= 12.0; x += 1.5)
            {
                double left = CraneAnalysis.Evaluate(crane, x, 50_000.0).MinDeflectionY;
                double right = CraneAnalysis.Evaluate(crane, Span - x, 50_000.0).MinDeflectionY;
                Assert.AreEqual(left, right, 1e-9, $"Symmetrie x = {x}");
                Assert.IsTrue(left >= mid - 1e-12, "Größte Durchbiegung bei Laststellung in Feldmitte");
            }
        }

        [TestMethod]
        public void PrattDiagonals_AreInTension_UnderGravityLoad()
        {
            var crane = PortalCrane.CreateDefault();
            var st = CraneAnalysis.Evaluate(crane, 12.0, 50_000.0);

            // Diagonalen = letzte 8 Stäbe, Querkraft je Seite 25 kN -> N = 25 kN / sin 45° = 35,36 kN (Zug)
            foreach (var diag in crane.Model.Elements.Skip(25))
            {
                Assert.AreEqual(25_000.0 * Math.Sqrt(2.0), st.Solution.ElementForces[diag.Id], 1e-3);
            }
        }

        [TestMethod]
        public void RemovingDiagonal_CreatesMechanism_CholeskyThrows()
        {
            var crane = PortalCrane.CreateDefault();
            crane.Model.Elements.RemoveAt(crane.Model.Elements.Count - 1); // letzte Diagonale entfernen

            Assert.ThrowsException<InvalidOperationException>(() => CraneAnalysis.Evaluate(crane, 12.0, 50_000.0));
        }

        [TestMethod]
        public void T03Import_UsesTopNodesAsTrack_AndDropsJsonLoads()
        {
            const string json = """
            {
              "Nodes": [
                { "Id": 1, "X": 0.0, "Y": 0.0, "IsFixedSupport": true },
                { "Id": 2, "X": 4.0, "Y": 0.0, "IsRollerSupport": true },
                { "Id": 3, "X": 0.0, "Y": 2.0 },
                { "Id": 5, "X": 4.0, "Y": 2.0 }
              ],
              "Bars": [
                { "Id": 1, "NodeAId": 1, "NodeBId": 2 },
                { "Id": 2, "NodeAId": 3, "NodeBId": 5 },
                { "Id": 3, "NodeAId": 1, "NodeBId": 3 },
                { "Id": 4, "NodeAId": 2, "NodeBId": 5 },
                { "Id": 5, "NodeAId": 3, "NodeBId": 2 }
              ],
              "Loads": [ { "NodeId": 5, "Fx": 7.0, "Fy": -3.0 } ]
            }
            """;

            var section = TubeSection.Tube80x5;
            var model = T03TrussImporter.FromJson(json, 210e9, section.Area);
            var crane = PortalCrane.FromModel(model, section, "T03-Test");

            Assert.AreEqual(2, crane.TrackNodes.Count);
            Assert.AreEqual(0.0, crane.TrackStart, 1e-12);
            Assert.AreEqual(4.0, crane.TrackEnd, 1e-12);
            Assert.AreEqual(0.0, crane.Model.ExternalForces.Sum(v => Math.Abs(v)), 1e-12, "JSON-Lasten verworfen");
            Assert.IsTrue(crane.Model.Elements.All(e => Math.Abs(e.Area - section.Area) < 1e-15));

            var st = CraneAnalysis.Evaluate(crane, 2.0, 10_000.0);
            Assert.IsTrue(st.IsEquilibriumSatisfied);
        }

        // -----------------------------------------------------------------
        // Verheiratung mit meiner T03-Übung
        // -----------------------------------------------------------------

        [TestMethod]
        public void DefaultCrane_IsBuiltFromT03Model_WithT03NodeNames()
        {
            var crane = PortalCrane.CreateDefault();

            Assert.IsNotNull(crane.Geometry);
            Assert.AreEqual("U1", crane.NameOf(crane.Model.Nodes[0]));
            Assert.AreEqual("O5", crane.NameOf(crane.TrackNodes[4]), "Feldmitte des Obergurts");
            Assert.IsTrue(crane.TrackNodes.All(n => crane.NameOf(n).StartsWith("O")));
        }

        [TestMethod]
        public void T03JsonRoundTrip_PortalCrane_KeepsTopologyAndSupports()
        {
            var truss = TrussGeometry.CreatePortalCraneTruss();
            var back = TrussSerializer.FromJson(TrussSerializer.ToJson(truss));

            Assert.AreEqual(18, back.Nodes.Count);
            Assert.AreEqual(33, back.Bars.Count);
            Assert.IsTrue(back.Nodes.Single(n => n.Name == "U1").IsFixedSupport);
            Assert.IsTrue(back.Nodes.Single(n => n.Name == "U9").IsRollerSupport);
        }

        [TestMethod]
        public void T03PrattTruss_FromMyHomework_SymmetricLoads()
        {
            // Pratt-Träger aus T03 (12 m, 2 x 35 kN an O2/O3) mit den Lasten aus T03 rechnen
            var (model, names) = T03Bridge.ToFemModel(TrussGeometry.CreateIndustrialPrattTruss(), TubeSection.Tube80x5);
            var sol = CholeskySolver.Solve(model);

            Assert.IsTrue(sol.IsEquilibriumSatisfied);
            Assert.AreEqual("U4", names[3]);
            Assert.AreEqual(35_000.0, sol.ReactionForces[model.Nodes[0].DofY], 1e-6);
            Assert.AreEqual(35_000.0, sol.ReactionForces[model.Nodes[3].DofY], 1e-6);
        }

        [TestMethod]
        public void T03CantileverCrane_VerticalRollerAtWall_IsMechanism()
        {
            // Ohne Wandlager-Regel hält der Importer O1 vertikal -> Drehung um U1 frei -> K_ff singulär
            var (model, _) = T03Bridge.ToFemModel(TrussGeometry.CreateCantileverCraneTruss(), TubeSection.Tube80x5,
                applyWallRollerRule: false);

            Assert.ThrowsException<InvalidOperationException>(() => CholeskySolver.Solve(model));
        }

        [TestMethod]
        public void T03CantileverCrane_WallRoller_ReactionsMatchMomentEquilibrium()
        {
            var truss = TrussGeometry.CreateCantileverCraneTruss();
            var (model, names) = T03Bridge.ToFemModel(truss, TubeSection.Tube80x5);
            var sol = CholeskySolver.Solve(model);

            var u1 = model.Nodes[0];
            var o1 = model.Nodes[5];
            Assert.AreEqual("O1", names[o1.Id]);
            Assert.IsTrue(model.FixedDofs.Contains(o1.DofX) && !model.FixedDofs.Contains(o1.DofY), "O1 = Wandlager");

            // Lasten aus T03: 40 kN bei x = 12 m, 20 kN bei x = 6 m, Hebelarm der Wandlager h = 4 m
            Assert.AreEqual(-150_000.0, sol.ReactionForces[o1.DofX], 1e-6, "R_O1,x = -(12*40 + 6*20)/4");
            Assert.AreEqual(150_000.0, sol.ReactionForces[u1.DofX], 1e-6);
            Assert.AreEqual(60_000.0, sol.ReactionForces[u1.DofY], 1e-6);
            Assert.AreEqual(0.0, CraneAnalysis.ComputeMomentSum(model, sol), 1e-6);
        }

        [TestMethod]
        public void TrackSide_Bottom_UsesLowerChord_EvenForSlopedTopChord()
        {
            var crane = PortalCrane.FromT03(TrussGeometry.CreateCantileverCraneTruss(), TubeSection.Tube80x5, "Ausleger");
            Assert.IsTrue(crane.TrackNodes.Select(crane.NameOf).SequenceEqual(new[] { "O1", "O2", "O3", "O4", "O5" }));

            crane.SetTrack(TrackSide.Bottom);
            Assert.IsTrue(crane.TrackNodes.Select(crane.NameOf).SequenceEqual(new[] { "U1", "U2", "U3", "U4", "U5" }));

            var st = CraneAnalysis.Evaluate(crane, 12.0, 50_000.0);
            Assert.IsTrue(st.IsEquilibriumSatisfied);
        }
    }
}
