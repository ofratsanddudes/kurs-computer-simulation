using HybridZeroCrossing.TrackA.Hybrid;

namespace HybridZeroCrossing.TrackA.Models
{
    /// <summary>Stellung des 5/2-Wegeventils.</summary>
    public enum ValvePosition
    {
        Einfahren,  // Kammer 2 belüftet (p0), Kammer 1 entlüftet (p_amb)
        Ausfahren   // Kammer 1 belüftet (p0), Kammer 2 entlüftet (p_amb)
    }

    /// <summary>Diskreter Mechanik-Modus des hybriden Automaten.</summary>
    public enum PistonMode
    {
        Moving,       // freie Fahrt, beide Anschlag-Funktionen aktiv
        AtStopLeft,   // Haftung am Anschlag x_min = 0
        AtStopRight   // Haftung am Anschlag x_max = L
    }

    /// <summary>
    /// Pneumatischer Zylinder mit zwei harten Endanschlägen als hybrider Automat.
    /// Zustandsvektor x = [x, v, p1, p2]:
    ///   x  Kolbenposition [m], v Geschwindigkeit [m/s], p1/p2 Kammerdrücke [Pa].
    /// Zero-Crossing-Funktionen (Index):
    ///   0: z_links  = x - x_min        (nur im Modus Moving)
    ///   1: z_rechts = x_max - x        (nur im Modus Moving)
    ///   2: z_los    = F_Haft - F_weg   (nur in AtStop*: F_weg = Druckkraft, die vom Anschlag wegzeigt)
    /// </summary>
    public sealed class PneumaticCylinderModel : IHybridModel
    {
        public const int IndexLeft = 0;
        public const int IndexRight = 1;
        public const int IndexRelease = 2;

        public CylinderParameters P { get; }
        public ValvePosition Valve { get; set; } = ValvePosition.Einfahren;
        public PistonMode Mode { get; private set; } = PistonMode.AtStopLeft;

        public PneumaticCylinderModel(CylinderParameters? parameters = null)
        {
            P = parameters ?? new CylinderParameters();
        }

        /// <summary>Ruhelage zu Beginn: Kolben hinten in Haftung, Ventil "Einfahren", Drücke eingeschwungen.</summary>
        public double[] InitialState()
        {
            Mode = PistonMode.AtStopLeft;
            Valve = ValvePosition.Einfahren;
            return new[] { 0.0, 0.0, P.AmbientPressure, P.SupplyPressure };
        }

        public (double p1Soll, double p2Soll) TargetPressures() => Valve == ValvePosition.Ausfahren
            ? (P.SupplyPressure, P.AmbientPressure)
            : (P.AmbientPressure, P.SupplyPressure);

        /// <summary>Resultierende Druckkraft p1·A1 - p2·A2 [N] (positiv = Richtung Ausfahren).</summary>
        public double PressureForce(double[] x) => x[2] * P.AreaPiston - x[3] * P.AreaRod;

        /// <summary>Druckkraft, die den Kolben vom aktuellen Anschlag wegzieht (nur in AtStop* sinnvoll).</summary>
        public double ForceAwayFromStop(double[] x) => Mode switch
        {
            PistonMode.AtStopLeft => PressureForce(x),
            PistonMode.AtStopRight => -PressureForce(x),
            _ => 0.0
        };

        public double[] Derivatives(double t, double[] x)
        {
            var (p1Soll, p2Soll) = TargetPressures();
            double dp1 = (p1Soll - x[2]) / P.PressureTimeConstant;
            double dp2 = (p2Soll - x[3]) / P.PressureTimeConstant;

            if (Mode != PistonMode.Moving)
            {
                // Haftung am Anschlag: x und v eingefroren, die Kammern füllen/entleeren sich weiter
                return new[] { 0.0, 0.0, dp1, dp2 };
            }

            double v = x[1];
            double fPressure = PressureForce(x);
            double fFriction;
            if (Math.Abs(v) > 1e-12)
            {
                fFriction = P.CoulombFriction * Math.Sign(v);
            }
            else
            {
                // v = 0 (z. B. direkt nach dem Losbrechen): Reibung wirkt gegen die antreibende Kraft
                fFriction = Math.Sign(fPressure) * Math.Min(Math.Abs(fPressure), P.CoulombFriction);
            }

            double a = (fPressure - P.Damping * v - fFriction) / P.Mass;
            return new[] { v, a, dp1, dp2 };
        }

        public double[] Indicators(double[] x)
        {
            if (Mode == PistonMode.Moving)
            {
                return new[] { x[0] - 0.0, P.Stroke - x[0], 1.0 };
            }
            return new[] { 1.0, 1.0, P.StaticFriction - ForceAwayFromStop(x) };
        }

        public HybridEvent HandleEvent(int index, double t, double[] x, double residual)
        {
            if (index == IndexRelease)
            {
                return Release(t, x, residual, "F_weg = F_Haft (Bisektion)");
            }

            bool right = index == IndexRight;
            string where = right ? "rechts" : "links";
            double vMinus = x[1];
            x[0] = right ? P.Stroke : 0.0; // exakt auf die Anschlagfläche setzen

            // Zeno-Schutz 1: Aufprall langsamer als eps_v -> kein Stoß mehr, sondern Haftung
            if (Math.Abs(vMinus) < P.ZenoVelocity)
            {
                StickAt(right, x);
                return new HybridEvent(t, HybridEventKind.Stick, where, vMinus, 0.0, residual,
                    $"|v-| = {Math.Abs(vMinus) * 1000:F1} mm/s < eps_v");
            }

            // Stoß mit Restitutionskoeffizient: v+ = -e · v-
            x[1] = -P.Restitution * vMinus;
            return new HybridEvent(t, HybridEventKind.Impact, where, vMinus, x[1], residual, "Anschlagstoß");
        }

        public HybridEvent HandleBoundaryStart(int index, double t, double[] x)
        {
            if (index == IndexRelease)
            {
                // Losbrech-Bedingung war schon zu Schrittbeginn erfüllt (z. B. nach Parameteränderung)
                return Release(t, x, 0.0, "F_weg >= F_Haft bei Schrittbeginn");
            }

            // Zeno-Schutz 2: Kolben liegt am Anschlag, prallt ab, ist aber nach diesem Schritt schon wieder
            // dahinter. Der ganze Rückprallbogen ist kürzer als ein Schritt -> Chattering -> Haftung.
            bool right = index == IndexRight;
            double vBefore = x[1];
            StickAt(right, x);
            return new HybridEvent(t, HybridEventKind.Stick, right ? "rechts" : "links", vBefore, 0.0, 0.0,
                "Rückprall kürzer als ein Schritt (Chattering)");
        }

        private void StickAt(bool right, double[] x)
        {
            x[0] = right ? P.Stroke : 0.0;
            x[1] = 0.0;
            Mode = right ? PistonMode.AtStopRight : PistonMode.AtStopLeft;
        }

        private HybridEvent Release(double t, double[] x, double residual, string reason)
        {
            string where = Mode == PistonMode.AtStopRight ? "rechts" : "links";
            Mode = PistonMode.Moving; // x bleibt am Anschlag, v = 0, die Nettokraft zeigt jetzt weg
            return new HybridEvent(t, HybridEventKind.Release, where, 0.0, 0.0, residual, reason);
        }

        /// <summary>Setzt den Mechanik-Modus direkt (für Tests und Szenarien, nicht für die Simulation).</summary>
        public void SetMode(PistonMode mode) => Mode = mode;

        /// <summary>Kinetische Energie 0.5·m·v² [J].</summary>
        public double KineticEnergy(double[] x) => 0.5 * P.Mass * x[1] * x[1];
    }
}
