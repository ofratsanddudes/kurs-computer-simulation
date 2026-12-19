namespace HybridZeroCrossing.TrackA.Hybrid
{
    /// <summary>
    /// Vorzeichenwechsel-Bisektion auf dem normierten Intervall alpha in [0, 1]
    /// (gleiches Verfahren wie BisectionRootFinder.FindRoot aus Stufe 1, zusätzlich mit Iterationszähler).
    /// </summary>
    public static class Bisection
    {
        public static double FindRoot(Func<double, double> evalZ, double zStart, out int iterations,
            double tol = 1e-12, int maxIterations = 60)
        {
            double alphaLeft = 0.0;
            double alphaRight = 1.0;
            double zLeft = zStart;
            iterations = 0;

            while (iterations < maxIterations && (alphaRight - alphaLeft) > tol)
            {
                iterations++;
                double alphaMid = 0.5 * (alphaLeft + alphaRight);
                double zMid = evalZ(alphaMid);

                if (Math.Abs(zMid) < 1e-12)
                {
                    return alphaMid;
                }

                if (zLeft * zMid <= 0.0)
                {
                    alphaRight = alphaMid;
                }
                else
                {
                    alphaLeft = alphaMid;
                    zLeft = zMid;
                }
            }

            // Rechte Intervallgrenze: z(alphaRight) <= 0, d. h. das Event liegt sicher im Teilschritt
            // (die Mitte könnte knapp davor liegen und den Kontakt im nächsten Teilschritt "verlieren").
            return alphaRight;
        }
    }
}
