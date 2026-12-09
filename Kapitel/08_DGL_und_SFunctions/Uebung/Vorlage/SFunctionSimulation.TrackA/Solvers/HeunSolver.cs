using System;
using SFunctionSimulation.TrackA.Core;

namespace SFunctionSimulation.TrackA.Solvers
{
    /// <summary>
    /// Verfahren von Heun (RK2, explizite Trapezregel):
    ///   k1 = f(t, x, u)
    ///   k2 = f(t + h, x + h*k1, u)
    ///   x_{k+1} = x_k + h/2 * (k1 + k2)
    /// Globale Ordnung O(h^2). Stabil für |1 + z + z^2/2| &lt;= 1 (reell: z &gt;= -2).
    /// </summary>
    public static class HeunSolver
    {
        public static double[] Step(ISFunction system, double t, double[] x, double[] u, double h)
        {
            int n = system.StateDimension;

            // Prädiktor: Euler-Schritt
            double[] k1 = system.ComputeDerivatives(t, x, u);
            double[] xPred = new double[n];
            for (int i = 0; i < n; i++)
            {
                xPred[i] = x[i] + h * k1[i];
            }

            // Korrektor: Steigung am Ende des Schritts
            double[] k2 = system.ComputeDerivatives(t + h, xPred, u);

            double[] xNext = new double[n];
            double hHalf = 0.5 * h;
            for (int i = 0; i < n; i++)
            {
                xNext[i] = x[i] + hHalf * (k1[i] + k2[i]);
            }
            return xNext;
        }
    }
}
