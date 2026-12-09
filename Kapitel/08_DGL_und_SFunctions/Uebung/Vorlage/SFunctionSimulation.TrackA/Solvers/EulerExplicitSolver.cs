using System;
using SFunctionSimulation.TrackA.Core;

namespace SFunctionSimulation.TrackA.Solvers
{
    /// <summary>
    /// Expliziter Euler (RK1): x_{k+1} = x_k + h * f(t_k, x_k, u_k).
    /// Globale Ordnung O(h). Stabil nur für |1 + h*lambda| &lt;= 1 (Dahlquist).
    /// </summary>
    public static class EulerExplicitSolver
    {
        public static double[] Step(ISFunction system, double t, double[] x, double[] u, double h)
        {
            int n = system.StateDimension;
            double[] k1 = system.ComputeDerivatives(t, x, u);

            // Neues Array -> x wird nicht verändert (seiteneffektfrei)
            double[] xNext = new double[n];
            for (int i = 0; i < n; i++)
            {
                xNext[i] = x[i] + h * k1[i];
            }
            return xNext;
        }
    }
}
