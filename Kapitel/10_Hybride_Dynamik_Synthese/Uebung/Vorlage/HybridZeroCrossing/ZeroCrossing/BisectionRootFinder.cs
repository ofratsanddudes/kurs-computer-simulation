using System;
using HybridZeroCrossing.Hybrid;

namespace HybridZeroCrossing.ZeroCrossing
{
    public record RootFinderResult(
        double ImpactTime, 
        double[] StateBeforeReset, 
        double[] StateAfterReset, 
        double RemainingStep, 
        int Iterations, 
        double IndicatorResidual);

    /// <summary>
    /// Bisektions-Wurzelsucher zur Lokalisierung von Zero-Crossing-Ereignissen z(x) = 0.
    /// Halbiert das Zeitschritt-Intervall [t_k, t_{k+1}], bis |z(x)| &lt; epsilon_z erreicht ist.
    /// </summary>
    public static class BisectionRootFinder
    {
        /// <summary>
        /// Berechnet den normierten Nullstellen-Bruchteil alpha* in [0, 1] mittels Vorzeichenwechsel-Bisektion.
        /// </summary>
        /// <param name="evalZ">Wertet die Schaltfunktion z(alpha) für alpha in [0, 1] aus.</param>
        /// <param name="zStart">Startwert z(0) am Intervallanfang.</param>
        /// <param name="tol">Intervall-Abbruchtoleranz für (alphaRight - alphaLeft).</param>
        /// <param name="maxIterations">Maximale Anzahl Bisektionsschritte.</param>
        public static double FindRoot(
            Func<double, double> evalZ,
            double zStart,
            double tol = 1e-10,
            int maxIterations = 60)
        {
            // [Stufe 1 - Aufgabe 1.1] Vorzeichenwechsel-Bisektion auf alpha in [0, 1]
            // Invariante: z(alphaLeft) und z(alphaRight) haben verschiedene Vorzeichen,
            // die Nullstelle alpha* liegt also immer in [alphaLeft, alphaRight].
            double alphaLeft = 0.0;
            double alphaRight = 1.0;
            double zLeft = zStart;

            for (int i = 0; i < maxIterations && (alphaRight - alphaLeft) > tol; i++)
            {
                double alphaMid = 0.5 * (alphaLeft + alphaRight);
                double zMid = evalZ(alphaMid);

                if (Math.Abs(zMid) < 1e-12)
                {
                    return alphaMid; // Nullstelle (praktisch) exakt getroffen
                }

                if (zLeft * zMid <= 0.0)
                {
                    alphaRight = alphaMid; // Vorzeichenwechsel liegt in der linken Hälfte
                }
                else
                {
                    alphaLeft = alphaMid;  // Vorzeichenwechsel liegt in der rechten Hälfte
                    zLeft = zMid;
                }
            }

            return 0.5 * (alphaLeft + alphaRight);
        }

        /// <summary>
        /// Sucht den exakten Schaltzeitpunkt t* im Intervall [t_start, t_start + h].
        /// </summary>
        /// <param name="system">Das hybride System.</param>
        /// <param name="tStart">Startzeit des Zeitschritts.</param>
        /// <param name="xStart">Zustand bei tStart.</param>
        /// <param name="h">Gesamtschrittweite des Intervalls.</param>
        /// <param name="epsilonZ">Toleranz für |z(x)| (z. B. 1e-6 m).</param>
        /// <param name="maxIterations">Maximale Anzahl Bisektionsschritte.</param>
        public static RootFinderResult FindRoot(
            IHybridSystem system, 
            double tStart, 
            double[] xStart, 
            double h, 
            double epsilonZ = 1e-6, 
            int maxIterations = 60)
        {
            double zStart = system.ZeroCrossingIndicator(xStart);
            int evalCount = 0;

            double alphaStar = FindRoot(alpha =>
            {
                evalCount++;
                double[] xProbe = IntegrateSubstep(system, tStart, xStart, alpha * h);
                return system.ZeroCrossingIndicator(xProbe);
            }, zStart, tol: Math.Min(1e-10, epsilonZ / Math.Max(h, 1.0)), maxIterations: maxIterations);

            double dtImpact = alphaStar * h;
            double exactImpactTime = tStart + dtImpact;
            double remainingStep = (1.0 - alphaStar) * h;

            double[] xImpact = IntegrateSubstep(system, tStart, xStart, dtImpact);
            double zMid = system.ZeroCrossingIndicator(xImpact);

            double[] stateBefore = (double[])xImpact.Clone();
            double[] stateAfter = (double[])xImpact.Clone();

            // Diskreten Reset ausführen
            system.ApplyDiscreteReset(ref stateAfter);

            return new RootFinderResult(
                ImpactTime: exactImpactTime,
                StateBeforeReset: stateBefore,
                StateAfterReset: stateAfter,
                RemainingStep: remainingStep,
                Iterations: evalCount,
                IndicatorResidual: zMid
            );
        }

        /// <summary>
        /// Führt einen kontinuierlichen Zwischenintegrationsschritt (Heun / RK2) aus.
        /// Exakt 2. Ordnung - für freie Wurfdynamik unter konstanter Gravitation analytisch exakt!
        /// </summary>
        public static double[] IntegrateSubstep(IHybridSystem system, double t, double[] x, double dt)
        {
            int n = x.Length;
            double[] k1 = system.ComputeDerivatives(t, x);

            double[] xTemp = new double[n];
            for (int i = 0; i < n; i++)
            {
                xTemp[i] = x[i] + dt * k1[i];
            }

            double[] k2 = system.ComputeDerivatives(t + dt, xTemp);

            double[] next = new double[n];
            for (int i = 0; i < n; i++)
            {
                next[i] = x[i] + 0.5 * dt * (k1[i] + k2[i]);
            }

            return next;
        }
    }
}
