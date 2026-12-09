using System;
using SFunctionSimulation.TrackA.Core;

namespace SFunctionSimulation.TrackA.Solvers
{
    public enum SolverType
    {
        EulerRK1,
        HeunRK2,
        RungeKutta4
    }

    /// <summary>
    /// Gemeinsamer Einstieg für alle Integratoren, damit UI und Benchmark den Solver austauschen können.
    /// </summary>
    public static class OdeSolver
    {
        public static double[] Step(SolverType type, ISFunction system, double t, double[] x, double[] u, double h)
        {
            return type switch
            {
                SolverType.EulerRK1 => EulerExplicitSolver.Step(system, t, x, u, h),
                SolverType.HeunRK2 => HeunSolver.Step(system, t, x, u, h),
                SolverType.RungeKutta4 => RungeKutta4Solver.Step(system, t, x, u, h),
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }

        /// <summary>Theoretische Konvergenzordnung p (globaler Fehler ~ h^p).</summary>
        public static int Order(SolverType type) => type switch
        {
            SolverType.EulerRK1 => 1,
            SolverType.HeunRK2 => 2,
            _ => 4
        };

        public static string DisplayName(SolverType type) => type switch
        {
            SolverType.EulerRK1 => "Euler (RK1)",
            SolverType.HeunRK2 => "Heun (RK2)",
            _ => "Runge-Kutta 4"
        };
    }
}
