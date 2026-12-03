using System;
using System.Collections.Generic;
using System.Linq;
using TrussFemSolver.TrackA.Fem;
using TrussFemSolver.TrackA.Models;

namespace TrussFemSolver.TrackA.Analysis
{
    /// <summary>Gurt, auf dem die Laufkatze fährt.</summary>
    public enum TrackSide
    {
        Top,    // Obergurt: je x-Spalte der oberste Knoten
        Bottom  // Untergurt: je x-Spalte der unterste Knoten (hängende Laufkatze)
    }

    /// <summary>
    /// Kranträger als FEM-Modell mit Laufbahn (nach x sortiert) für die Wanderlast.
    /// Hält zusätzlich das T03-Datenmodell, damit Knotennamen und DIN-Bemaßung aus T03 weiterverwendet werden.
    /// </summary>
    public sealed class PortalCrane
    {
        public GlobalStiffnessMatrix Model { get; }
        public IReadOnlyList<Node> TrackNodes { get; private set; }
        public TrackSide Track { get; private set; }
        public TubeSection Section { get; }
        public string Name { get; }
        public TrussGeometry? Geometry { get; }
        public IReadOnlyDictionary<int, string> NodeNames { get; }

        public double TrackStart => TrackNodes[0].X;
        public double TrackEnd => TrackNodes[^1].X;

        public PortalCrane(
            GlobalStiffnessMatrix model,
            TubeSection section,
            string name,
            TrackSide track = TrackSide.Top,
            TrussGeometry? geometry = null,
            IReadOnlyDictionary<int, string>? nodeNames = null)
        {
            Model = model;
            Section = section;
            Name = name;
            Geometry = geometry;
            NodeNames = nodeNames ?? model.Nodes.ToDictionary(n => n.Id, n => $"K{n.Id + 1}");

            // Lasten aus T03/JSON verwerfen: die Belastung gibt die Laufkatze vor
            model.ClearExternalForces();

            TrackNodes = Array.Empty<Node>();
            SetTrack(track);
        }

        public string NameOf(Node n) => NodeNames.TryGetValue(n.Id, out var s) ? s : $"K{n.Id + 1}";

        /// <summary>
        /// Wählt die Laufbahn: je x-Spalte der oberste (Obergurt) bzw. unterste Knoten (Untergurt).
        /// Funktioniert damit auch für geneigte Gurte (z. B. T03-Auslegerkran).
        /// </summary>
        public void SetTrack(TrackSide side)
        {
            var track = Model.Nodes
                .GroupBy(n => Math.Round(n.X, 6))
                .Select(g => side == TrackSide.Top ? g.OrderByDescending(n => n.Y).First() : g.OrderBy(n => n.Y).First())
                .OrderBy(n => n.X)
                .ToList();

            if (track.Count < 2)
                throw new InvalidOperationException("Die Laufbahn braucht mindestens zwei Knoten mit unterschiedlichem x.");

            Track = side;
            TrackNodes = track;
        }

        // -----------------------------------------------------------------
        // Modelle
        // -----------------------------------------------------------------

        /// <summary>
        /// Standardträger 24 m x 3 m, 8 Felder (18 Knoten, 33 Stäbe), als T03-Modell erzeugt und über
        /// TrussSerializer-JSON + T03TrussImporter in die FEM übernommen.
        /// </summary>
        public static PortalCrane CreateDefault(
            double span = 24.0,
            double height = 3.0,
            int fields = 8,
            TubeSection? section = null)
        {
            section ??= TubeSection.Tube80x5;
            var truss = TrussGeometry.CreatePortalCraneTruss(span, height, fields);
            return FromT03(truss, section, $"Portalkran {span:0.#} m, {fields} Felder");
        }

        /// <summary>Beliebiges T03-Modell (aus meiner T03-Übung oder aus einer T03-JSON-Datei).</summary>
        public static PortalCrane FromT03(TrussGeometry truss, TubeSection section, string name, TrackSide track = TrackSide.Top)
        {
            var (model, names) = T03Bridge.ToFemModel(truss, section);
            return new PortalCrane(model, section, name, track, truss, names);
        }

        /// <summary>Bereits fertiges FEM-Modell (z. B. direkt aus dem T03TrussImporter).</summary>
        public static PortalCrane FromModel(GlobalStiffnessMatrix model, TubeSection section, string name, TrackSide track = TrackSide.Top)
            => new(model, section, name, track);

        // -----------------------------------------------------------------
        // Wanderlast
        // -----------------------------------------------------------------

        /// <summary>
        /// Verteilt die Laufkatzenlast linear auf die beiden benachbarten Laufbahnknoten
        /// (Hebelgesetz: F_k = F (1 - xi), F_k+1 = F xi) und ersetzt alle bisherigen Lasten.
        /// </summary>
        /// <param name="x">Position der Laufkatze [m], wird auf die Laufbahn begrenzt</param>
        /// <param name="loadN">Betrag der Last [N], wirkt nach unten</param>
        public void ApplyTrolleyLoad(double x, double loadN)
        {
            Model.ClearExternalForces();

            var (k, xi) = LocateOnTrack(x);
            Node left = TrackNodes[k];
            Node right = TrackNodes[k + 1];

            Model.SetExternalForce(left.DofY, Model.ExternalForces[left.DofY] - loadN * (1.0 - xi));
            Model.SetExternalForce(right.DofY, Model.ExternalForces[right.DofY] - loadN * xi);
        }

        /// <summary>
        /// Liefert das Laufbahnfeld k und die normierte Lage xi in [0, 1] innerhalb des Feldes.
        /// </summary>
        public (int Segment, double Xi) LocateOnTrack(double x)
        {
            x = Math.Clamp(x, TrackStart, TrackEnd);

            for (int k = 0; k < TrackNodes.Count - 1; k++)
            {
                double x0 = TrackNodes[k].X;
                double x1 = TrackNodes[k + 1].X;
                if (x <= x1 || k == TrackNodes.Count - 2)
                {
                    double len = x1 - x0;
                    double xi = len > 1e-12 ? (x - x0) / len : 0.0;
                    return (k, Math.Clamp(xi, 0.0, 1.0));
                }
            }

            return (TrackNodes.Count - 2, 1.0);
        }
    }
}
