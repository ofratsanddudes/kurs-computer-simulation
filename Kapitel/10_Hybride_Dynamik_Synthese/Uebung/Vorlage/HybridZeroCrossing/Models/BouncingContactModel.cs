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
            // Elastischer Rückstoß: v^+ = -e * v^-
            x[1] = -Restitution * vBefore;
            double eAfter = ComputeTotalEnergy(x);
            LastEnergyRatio = eBefore > 1e-9 ? eAfter / eBefore : 0.0;
            return false;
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

            // 2. Prüfen auf Kontakt / Zero-Crossing bei Abwärtsbewegung
            if (zNext <= 0.0 && x[1] <= 0.0)
            {
                if (zStart <= 1e-7)
                {
                    // Liegt bereits auf/unter Kontaktschwelle
                    ApplyDiscreteReset(ref x);
                    bounced = true;
                    if (State == ContactState.RestingOnGround) return x;
                    return BisectionRootFinder.IntegrateSubstep(this, t, x, h);
                }

                // Zero-Crossing im Intervall detektiert -> Bisektion aufrufen
                var root = BisectionRootFinder.FindRoot(this, t, x, h);
                bounced = true;

                if (State == ContactState.RestingOnGround)
                {
                    return root.StateAfterReset;
                }

                // 3. Restzeitschritt nach dem Stoß fortsetzen
                if (root.RemainingStep > 1e-9)
                {
                    return BisectionRootFinder.IntegrateSubstep(this, root.ImpactTime, root.StateAfterReset, root.RemainingStep);
                }

                return root.StateAfterReset;
            }

            return xNextCandidate;
        }

        /// <summary>
        /// Führt einen hybriden Schritt mit Bisektion UND periodischer Takt-Klemmung (DiscreteSampleTime) durch.
        /// </summary>
        public double[] StepWithDiscreteSampleTime(double t, double[] x, double dt, out bool bounced, out bool sampled)
        {
            sampled = false;

            // TODO [Stufe 1 - Aufgabe 1.2]:
            // Implementieren Sie die periodische Takt-Klemmung (DiscreteSampleTime) mit ZeroOrderHold:
            // 1. Klemmen Sie den Zeitschritt auf den nächsten Abtastzeitpunkt:
            //    double timeStep = Math.Min(dt, NextSampleTime - t);
            //    if (timeStep < 0.0) timeStep = 0.0;
            //    double dtRemaining = dt - timeStep;
            // 2. Integrieren Sie `timeStep` hybrid über `StepWithBisection(t, x, timeStep, out bounced)`.
            // 3. Prüfen Sie, ob der Takt exakt getroffen wurde (`Math.Abs((t + timeStep) - NextSampleTime) < 1e-9`):
            //    - Rufen Sie `ZeroOrderHold(DiscreteStates, xNext)` auf,
            //    - setzen Sie `sampled = true; SampleCount++;`,
            //    - aktualisieren Sie `MaxSampleTimeError` und erhöhen Sie `NextSampleTime += SamplePeriod;`.
            // 4. Falls `dtRemaining > 1e-9`: Integrieren Sie den Restschritt `dtRemaining` ab `t + timeStep`
            //    ebenfalls über `StepWithBisection(...)`, damit das globale Zeitraster `dt` erhalten bleibt!

            // Platzhalter (ungeklemmt): überspringt exakte Takte bis Aufgabe 1.2 implementiert ist.
            return StepUnclampedSampling(t, x, dt, out bounced, out sampled);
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
