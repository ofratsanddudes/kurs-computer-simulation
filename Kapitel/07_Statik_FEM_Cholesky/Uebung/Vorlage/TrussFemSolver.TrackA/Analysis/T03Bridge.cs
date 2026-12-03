using System;
using System.Collections.Generic;
using System.Linq;
using TrussFemSolver.TrackA.Fem;
using TrussFemSolver.TrackA.Models;

namespace TrussFemSolver.TrackA.Analysis
{
    /// <summary>
    /// Verheiratung T03 -> T07: Mein T03-Datenmodell (TrussGeometry) wird über das JSON-Format
    /// meines TrussSerializer an den T03TrussImporter der Vorlage übergeben. Damit ist gleichzeitig
    /// geprüft, dass meine T03-Exportdateien direkt als FEM-Eingabe taugen.
    /// </summary>
    public static class T03Bridge
    {
        /// <summary>
        /// Erzeugt das FEM-Modell (mit den Lasten aus T03, kN -> N) und liefert die T03-Knotennamen je FEM-Knoten-Id.
        /// </summary>
        /// <param name="applyWallRollerRule">siehe <see cref="ApplyWallRollerRule"/></param>
        public static (GlobalStiffnessMatrix Model, IReadOnlyDictionary<int, string> NodeNames) ToFemModel(
            TrussGeometry truss,
            TubeSection section,
            double youngsModulus = 210e9,
            bool applyWallRollerRule = true)
        {
            string json = TrussSerializer.ToJson(truss);
            var model = T03TrussImporter.FromJson(json, youngsModulus, section.Area);

            // Der Importer vergibt die FEM-Ids in der Reihenfolge der T03-Knotenliste
            var names = new Dictionary<int, string>();
            for (int i = 0; i < truss.Nodes.Count; i++)
                names[i] = truss.Nodes[i].Name;

            if (applyWallRollerRule)
                ApplyWallRollerRule(truss, model);

            return (model, names);
        }

        /// <summary>
        /// T03 kennt beim Loselager keine Wirkungsrichtung, der Importer hält es immer vertikal (FixDof Y).
        /// Liegt ein Loselager aber senkrecht über oder unter einem Festlager (gleiches x), ist es ein Wandlager:
        /// Vertikal gehalten wäre der Träger ein Mechanismus (Drehung um das Festlager, K_ff singulär).
        /// So ist es auch in meiner T03-README zum Auslegerkran beschrieben: Das Loselager an O1 nimmt die
        /// horizontale Abstützkraft an der Wand auf. Das Lager wird daher auf horizontal (FixDof X) umgestellt.
        /// </summary>
        /// <returns>Anzahl der umgestellten Lager</returns>
        public static int ApplyWallRollerRule(TrussGeometry truss, GlobalStiffnessMatrix model)
        {
            int changed = 0;
            for (int i = 0; i < truss.Nodes.Count; i++)
            {
                var n = truss.Nodes[i];
                if (n.IsFixedSupport || !n.IsRollerSupport) continue;

                bool aboveFixed = truss.Nodes.Any(f => f.IsFixedSupport && !ReferenceEquals(f, n)
                                                       && Math.Abs(f.X - n.X) < 1e-9 && Math.Abs(f.Y - n.Y) > 1e-9);
                if (!aboveFixed) continue;

                var femNode = model.Nodes[i];
                model.FixedDofs.Remove(femNode.DofY);
                model.FixDof(femNode.DofX);
                changed++;
            }
            return changed;
        }
    }
}
