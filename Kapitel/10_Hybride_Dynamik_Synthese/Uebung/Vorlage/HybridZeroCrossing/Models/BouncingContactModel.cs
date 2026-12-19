using System;
using HybridZeroCrossing.Hybrid;
using HybridZeroCrossing.ZeroCrossing;

namespace HybridZeroCrossing.Models
{
    // TODO [Stufe 2 - Track A]: Erstellen Sie hierauf aufbauend ein neues Modell (z. B. PneumaticCylinderModel : IHybridSystem)
    // mit Kammerdrücken (p1, p2), 2 Endanschlägen (z_links, z_rechts), Endlagensensoren (S0, S1) und periodischer SPS-Taktkopplung (DiscreteSampleTime, Ts = 10 ms).
    // TODO [Stufe 2 - Track B]: Erstellen Sie hierauf aufbauend ein neues Modell (z. B. PinballModel : IHybridSystem)
    // mit 2D-Kugeldynamik (alpha = 6.5°), 2 aktiven Bumpern (e = 1.20), 4 Rechteckwänden (e = 0.75), periodischer ZOH-/Punkte-Abtastung (DiscreteSampleTime, Ts = 20 ms) und Auto-Abschuss.

    /// <summary>
    /// Bouncing-Ball-Modell mit Zero-Crossing-Bisektion und periodischer Taktkopplung (DiscreteSampleTime / ZeroOrderHold).
    /// Zustandsvektor: x[0] = y (Höhe des Ballmittelpunkts in m), x[1] = v (Vertikalgeschwindigkeit in m/s).
    /// </summary>
    public class BouncingContactModel : IHybridSystem
    {
        public double Mass { get; set; } = 1.0;                  // [kg]
        public double Gravity { get; set; } = 9.81;              // [m/s^2]
        public double Radius { get; set; } = 0.1;                // [m]
        public double Restitution { get; set; } = 0.8;           // Stoßzahl e in [0, 1]
        public double SamplePeriod { get; set; } = 0.05;         // Periodische Abtastzeit Ts [s] (DiscreteSampleTime)
        public double ZenoVelocityThreshold { get; set; } = 0.01; // Zeno-Schutz: |v^-| < eps_v -> Liegen [m/s]

        public int Dimension => 2;
        public ContactState State { get; set; } = ContactState.FreeFlight;

        public int BounceCount { get; private set; } = 0;
        public double MaxPenetration { get; private set; } = 0.0;      // [m]
        public double LastEnergyRatio { get; private set; } = 0.0;     // E_nach / E_vor beim letzten Stoß

        // Diskrete Taktkopplung (ZeroOrderHold)
        public double NextSampleTime { get; private set; } = 0.05;
        public double[] DiscreteStates { get; } = new double[2];       // [y_ZOH, v_ZOH]
        public int SampleCount { get; private set; } = 0;
        public double MaxSampleTimeError { get; private set; } = 0.0;  // [s] Abweichung vom exakten Soll-Takt

        public void Reset(double initialHeight = 5.0, double initialVelocity = 0.0)
        {
            State = ContactState.FreeFlight;
            BounceCount = 0;
            MaxPenetration = 0.0;
            LastEnergyRatio = 0.0;
            NextSampleTime = SamplePeriod;
            DiscreteStates[0] = initialHeight;
            DiscreteStates[1] = initialVelocity;
            SampleCount = 0;
            MaxSampleTimeError = 0.0;
        }

        /// <summary>
        /// Übernimmt die kontinuierlichen Messwerte u in das diskrete Halteglied (Zero-Order Hold).
        /// </summary>
        public static void ZeroOrderHold(double[] dStates, double[] u)
        {
            dStates[0] = u[0];
            if (dStates.Length > 1 && u.Length > 1)
            {
                dStates[1] = u[1];
            }
        }

        /// <summary>
        /// Übt einen vertikalen Stoßimpuls (z. B. Flipperfinger / manuelle Anregung) auf den Ball aus.
        /// </summary>
        public void ApplyVerticalImpulse(ref double[] x, double deltaV)
        {
            x[1] += deltaV;
            State = ContactState.FreeFlight;
        }

        public double[] ComputeDerivatives(double t, double[] x)
        {
            if (State == ContactState.RestingOnGround)
            {
                // Liegt stabil am Boden: dy/dt = 0, dv/dt = 0
                return new double[] { 0.0, 0.0 };
            }

            double v = x[1];
            double dy_dt = v;
            double dv_dt = -Gravity;

            return new double[] { dy_dt, dv_dt };
        }

        /// <summary>
        /// Zero-Crossing Indikatorfunktion z(y) = y - R.
        /// z > 0: Freier Flug
        /// z = 0: Exakte Kontaktoberfläche
        /// z &lt; 0: Unphysikalische Wandpenetration
        /// </summary>
        public double ZeroCrossingIndicator(double[] x)
        {
            return x[0] - Radius;
        }

        /// <summary>
        /// Diskreter Reset am Schaltpunkt t*:
        /// v^+ = -e * v^-
        /// </summary>
        public bool ApplyDiscreteReset(ref double[] x)
        {
            BounceCount++;
            double penetration = Math.Max(0.0, Radius - x[0]);
            if (penetration > MaxPenetration) MaxPenetration = penetration;

            double eBefore = ComputeTotalEnergy(x);
            x[0] = Radius; // Exakt auf Kontaktfläche positionieren

            double vBefore = x[1];

            // Zeno-Schutz: Aufprall zu langsam -> kein weiterer Stoß, Übergang in "Liegen"
            if (Math.Abs(vBefore) < ZenoVelocityThreshold)
            {
                EnterRestingOnGround(x);
                return true;
            }

            // Elastischer Rückstoß: v^+ = -e * v^-
            x[1] = -Restitution * vBefore;
            double eAfter = ComputeTotalEnergy(x);
            LastEnergyRatio = eBefore > 1e-9 ? eAfter / eBefore : 0.0;
            return false;
        }

        /// <summary>
        /// Zeno-Schutz: Ball liegt am Boden (y = R, v = 0), ComputeDerivatives liefert ab jetzt 0.
        /// Nur ein Kick (ApplyVerticalImpulse) bringt ihn zurück in den Freiflug.
        /// </summary>
        private void EnterRestingOnGround(double[] x)
        {
            x[0] = Radius;
            x[1] = 0.0;
            State = ContactState.RestingOnGround;
        }

        /// <summary>
        /// Integriert nach einem Stoß (Zustand auf der Kontaktfläche) die Restzeit dtRest.
        /// Liegt der Ball danach wieder unter der Kontaktfläche, war der ganze Rückprallbogen kürzer
        /// als der Restschritt: Auf- und Abstieg im selben Schritt erzeugen keinen Vorzeichenwechsel,
        /// den die Bisektion finden könnte. Das ist das Zeno-Chattering -> Übergang in "Liegen".
        /// </summary>
        private double[] ContinueAfterImpact(double t, double[] xAfterReset, double dtRest)
        {
            if (State == ContactState.RestingOnGround || dtRest <= 1e-9)
            {
                return xAfterReset;
            }

            double[] xNext = BisectionRootFinder.IntegrateSubstep(this, t, xAfterReset, dtRest);
            if (ZeroCrossingIndicator(xNext) < 0.0)
            {
                EnterRestingOnGround(xNext);
            }
            return xNext;
        }

        /// <summary>
        /// Berechnet die mechanische Gesamtenergie: E_tot = m*g*(y - R) + 0.5*m*v^2.
        /// </summary>
        public double ComputeTotalEnergy(double[] x)
        {
            double hEff = Math.Max(0.0, x[0] - Radius);
            double ePot = Mass * Gravity * hEff;
            double eKin = 0.5 * Mass * x[1] * x[1];
            return ePot + eKin;
        }

        /// <summary>
        /// Führt einen vollen hybriden Simulationsschritt mit Bisektions-Zero-Crossing durch.
        /// </summary>
        public double[] StepWithBisection(double t, double[] x, double h, out bool bounced)
        {
            bounced = false;
            if (State == ContactState.RestingOnGround)
            {
                return new double[] { Radius, 0.0 };
            }

            // 1. Probeschnitt ausführen
            double[] xNextCandidate = BisectionRootFinder.IntegrateSubstep(this, t, x, h);
            double zStart = ZeroCrossingIndicator(x);
            double zNext = ZeroCrossingIndicator(xNextCandidate);

            // 2. Prüfen auf Kontakt / Zero-Crossing
            //    Entscheidend ist z am Schrittende, nicht die Bewegungsrichtung am Schrittanfang:
            //    Auch ein Ball, der zu Schrittbeginn noch steigt, kann innerhalb von h den Boden erreichen.
            if (zNext <= 0.0)
            {
                if (zStart <= 1e-7)
                {
                    x = (double[])x.Clone(); // Eingangszustand des Aufrufers nicht verändern
                    if (x[1] > 0.0)
                    {
                        // Liegt auf der Kontaktfläche, steigt, ist aber nach h schon wieder darunter:
                        // Rückprallbogen kürzer als ein Schritt -> Zeno-Chattering -> Liegen
                        bounced = true;
                        EnterRestingOnGround(x);
                        return x;
                    }

                    // Liegt bereits auf/unter Kontaktschwelle und bewegt sich nach unten
                    ApplyDiscreteReset(ref x);
                    bounced = true;
                    return ContinueAfterImpact(t, x, h);
                }

                // Echter Vorzeichenwechsel z_k > 0, z_k+1 <= 0 im Intervall -> Bisektion aufrufen
                var root = BisectionRootFinder.FindRoot(this, t, x, h);
                bounced = true;

                // 3. Restzeitschritt (1 - alpha*) * h nach dem Stoß fortsetzen (inkl. Zeno-Prüfung)
                return ContinueAfterImpact(root.ImpactTime, root.StateAfterReset, root.RemainingStep);
            }

            return xNextCandidate;
        }

        /// <summary>
        /// Führt einen hybriden Schritt mit Bisektion UND periodischer Takt-Klemmung (DiscreteSampleTime) durch.
        /// </summary>
        public double[] StepWithDiscreteSampleTime(double t, double[] x, double dt, out bool bounced, out bool sampled)
        {
            sampled = false;
            bounced = false;

            // [Stufe 1 - Aufgabe 1.2] Periodische Takt-Klemmung (DiscreteSampleTime) mit ZeroOrderHold.
            // Der globale Schritt dt wird am Soll-Takt NextSampleTime geteilt:
            //   dt_step = min(dt, t_next - t)  ->  ZOH  ->  dt_rest = dt - dt_step
            // Als Schleife formuliert, damit auch dt > Ts (mehrere Takte pro Schritt) korrekt bleibt.
            double tCur = t;
            double dtRemaining = dt;
            double[] xNext = x;

            // Absicherung: liegt der Soll-Takt bereits in der Vergangenheit (z. B. nach Umschalten
            // aus dem ungeklemmten Modus), wird er auf das nächste zukünftige Raster gehoben.
            while (NextSampleTime < tCur - 1e-9)
            {
                NextSampleTime += SamplePeriod;
            }

            while (dtRemaining > 1e-9)
            {
                // 1. Takt-Klemmung auf den nächsten Abtastzeitpunkt
                double timeStep = Math.Min(dtRemaining, NextSampleTime - tCur);
                if (timeStep < 0.0) timeStep = 0.0;

                // 2. Hybrider Teilschritt (inkl. Zero-Crossing-Bisektion)
                if (timeStep > 0.0)
                {
                    xNext = StepWithBisection(tCur, xNext, timeStep, out bool bouncedPart);
                    bounced |= bouncedPart;
                }

                tCur += timeStep;
                dtRemaining -= timeStep;

                // 3. Exakte Takt-Auslösung -> Zero-Order Hold
                double sampleError = Math.Abs(tCur - NextSampleTime);
                if (sampleError < 1e-9)
                {
                    ZeroOrderHold(DiscreteStates, xNext);
                    sampled = true;
                    SampleCount++;
                    if (sampleError > MaxSampleTimeError) MaxSampleTimeError = sampleError;
                    NextSampleTime += SamplePeriod;
                }
                // 4. Restschritt: die Schleife integriert dtRemaining ab tCur weiter,
                //    damit das globale Zeitraster dt exakt erhalten bleibt.
            }

            return xNext;
        }

        /// <summary>
        /// Vergleichsverfahren ohne Takt-Klemmung: zeigt verpasste bzw. verjitterte Abtastzeitpunkte.
        /// </summary>
        public double[] StepUnclampedSampling(double t, double[] x, double dt, out bool bounced, out bool sampled)
        {
            sampled = false;
            double[] xNext = StepWithBisection(t, x, dt, out bounced);
            double tNext = t + dt;

            if (tNext >= NextSampleTime - 1e-9)
            {
                double error = Math.Abs(tNext - NextSampleTime);
                if (error > MaxSampleTimeError) MaxSampleTimeError = error;
                ZeroOrderHold(DiscreteStates, xNext);
                sampled = true;
                SampleCount++;
                while (NextSampleTime <= tNext + 1e-9)
                {
                    NextSampleTime += SamplePeriod;
                }
            }

            return xNext;
        }

        /// <summary>
        /// Führt einen naiven Festschritt ohne Wurzelsuche durch (Vergleichsverfahren).
        /// </summary>
        public double[] StepNaive(double t, double[] x, double h, out double penetration, out bool bounced)
        {
            penetration = 0.0;
            bounced = false;

            if (State == ContactState.RestingOnGround)
            {
                return new double[] { Radius, 0.0 };
            }

            double eBefore = ComputeTotalEnergy(x);
            double[] xNext = BisectionRootFinder.IntegrateSubstep(this, t, x, h);

            if (xNext[0] <= Radius)
            {
                penetration = Radius - xNext[0];
                bounced = true;
                BounceCount++;
                if (penetration > MaxPenetration) MaxPenetration = penetration;

                xNext[1] = -Restitution * xNext[1]; // Stoß auf penetriertem Niveau!
                double eAfter = ComputeTotalEnergy(xNext);
                LastEnergyRatio = eBefore > 1e-9 ? eAfter / eBefore : 0.0;
            }

            return xNext;
        }

        /// <summary>
        /// Berechnet die theoretische Zeno-Grenzzeit t_inf bis zum vollständigen Stillstand:
        /// t_0 = sqrt(2 * (h_0 - R) / g)
        /// t_inf = t_0 * (1 + e) / (1 - e)
        /// </summary>
        public static double TheoreticalZenoLimitTime(double h0, double r, double g, double e)
        {
            double deltaH = h0 - r;
            if (deltaH <= 0) return 0.0;
            double t0 = Math.Sqrt(2.0 * deltaH / g);
            return t0 * (1.0 + e) / (1.0 - e);
        }
    }
}
