using System;
using System.Collections.Generic;
using System.Linq;

namespace SFunctionSimulation.TrackA.Analysis
{
    /// <summary>Ein Abschnitt des Lastprofils: M_last wirkt im Intervall [Start, End).</summary>
    public record LoadStage(double Start, double End, double Torque, string Label);

    /// <summary>
    /// Stückweise konstantes Störlastmoment M_last(t) (A.3: Mehrstufen-Lastprofil).
    /// Kontext CNC-Vorschubachse: unterschiedliche Bearbeitungsschritte belasten die Achse unterschiedlich stark.
    /// </summary>
    public class LoadProfile
    {
        public string Name { get; }
        public IReadOnlyList<LoadStage> Stages { get; }

        public LoadProfile(string name, IEnumerable<LoadStage> stages)
        {
            Name = name;
            Stages = stages.OrderBy(s => s.Start).ToList();
        }

        // Lastmoment zum Zeitpunkt t (0, wenn keine Stufe aktiv)
        public double TorqueAt(double t)
        {
            foreach (var s in Stages)
            {
                if (t >= s.Start && t < s.End) return s.Torque;
            }
            return 0.0;
        }

        public override string ToString() => Name;

        /// <summary>
        /// Standardprofil: drei Laststufen 0,3 -> 0,6 -> 0,9 N*m.
        /// Die letzte Stufe liegt über dem Motormoment, das bei gederateter Spannung noch möglich ist.
        /// </summary>
        public static LoadProfile MultiStage() => new("Mehrstufen-Lastprofil (0,3 / 0,6 / 0,9 Nm)", new[]
        {
            new LoadStage(0.5, 1.5, 0.3, "Schlichten"),
            new LoadStage(1.5, 3.0, 0.6, "Schruppen"),
            new LoadStage(3.0, 4.0, 0.9, "Schwerzerspanung"),
        });

        public static LoadProfile Continuous(double torque, double start = 0.5) =>
            new($"Dauerlast {torque:0.0#} Nm", new[] { new LoadStage(start, double.MaxValue, torque, "Dauerlast") });

        public static LoadProfile None() => new("ohne Last", Array.Empty<LoadStage>());
    }
}
