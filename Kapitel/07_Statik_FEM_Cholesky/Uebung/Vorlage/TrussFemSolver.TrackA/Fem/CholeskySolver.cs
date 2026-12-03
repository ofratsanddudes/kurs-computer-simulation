using System;
using System.Collections.Generic;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace TrussFemSolver.TrackA.Fem
{
    public class FemSolution
    {
        public Vector<double> Displacements { get; init; } = new DenseVector(0);
        public Dictionary<int, double> ReactionForces { get; } = new();
        public Dictionary<int, double> ElementForces { get; } = new();
        public Dictionary<int, double> ElementStresses { get; } = new();

        public double SumFx { get; set; }
        public double SumFy { get; set; }
        public bool IsEquilibriumSatisfied => Math.Abs(SumFx) < 1e-8 && Math.Abs(SumFy) < 1e-8;
    }

    /// <summary>
    /// FEM-Löser unter Verwendung der Cholesky-Zerlegung (L * L^T) für symmetrisch positiv definite Steifigkeitsmatrizen K_ff.
    /// </summary>
    public class CholeskySolver
    {
        /// <summary>
        /// Relative Pivot-Schwelle: min(L_ii^2) / max(K_ii). Gesunde Tragwerke liegen bei 1e-3 ... 1e-1,
        /// ein Mechanismus wegen Rundungsfehlern bei ~1e-16.
        /// </summary>
        public const double PivotTolerance = 1e-10;

        /// <summary>
        /// Ein Mechanismus macht K_ff nur positiv SEMIdefinit. Exakt wäre ein Pivot 0 und Cholesky() würde werfen,
        /// durch Rundungsfehler bleibt er aber oft winzig positiv (z. B. ~1e-17 relativ) und die Lösung explodiert
        /// ohne Fehlermeldung. Deshalb werden die Pivots L_ii^2 relativ zur größten Diagonale von K_ff geprüft.
        /// </summary>
        private static void CheckPivots(Matrix<double> kff, Matrix<double> l)
        {
            double maxDiag = 0.0;
            for (int i = 0; i < kff.RowCount; i++) maxDiag = Math.Max(maxDiag, kff[i, i]);

            for (int i = 0; i < kff.RowCount; i++)
            {
                double pivot = l[i, i] * l[i, i];
                if (pivot < PivotTolerance * maxDiag)
                    throw new ArgumentException($"K_ff ist numerisch singulär (Pivot {i}: {pivot / maxDiag:E1} relativ).");
            }
        }

        /// <summary>
        /// Löst das statische FEM-Gleichungssystem exakt via Cholesky-Zerlegung.
        /// </summary>
        public static FemSolution Solve(GlobalStiffnessMatrix model)
        {
            var (freeDofs, prescribedDofs, kff, kpf, ff) = model.Partition();

            // 1. Cholesky-Faktorisierung: K_ff = L * L^T
            // Math.NET Cholesky().Solve(ff) führt Vorwärts- und Rückwärtssubstitution durch
            Vector<double> uf;
            try
            {
                var cholesky = kff.Cholesky();
                CheckPivots(kff, cholesky.Factor);
                uf = cholesky.Solve(ff);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Cholesky-Zerlegung fehlgeschlagen! Mögliche Ursachen: Unterbestimmte Lagerung (Starrkörper-Modus) oder singuläre K_ff.", ex);
            }

            // 2. Globalen Verschiebungsvektor u rekonstruieren (u_p = 0)
            var uGlobal = new DenseVector(model.TotalDofs);
            for (int i = 0; i < freeDofs.Length; i++)
            {
                uGlobal[freeDofs[i]] = uf[i];
            }

            // 3. Auflagerreaktionen berechnen: f_p = K_pf * u_f
            Vector<double> fp = kpf.Multiply(uf);

            var solution = new FemSolution
            {
                Displacements = uGlobal
            };

            for (int i = 0; i < prescribedDofs.Length; i++)
            {
                solution.ReactionForces[prescribedDofs[i]] = fp[i];
            }

            // 4. Elementkräfte und Spannungen berechnen
            foreach (var elem in model.Elements)
            {
                double n = elem.ComputeNormalForce(uGlobal);
                double sigma = elem.ComputeStress(uGlobal);
                solution.ElementForces[elem.Id] = n;
                solution.ElementStresses[elem.Id] = sigma;
            }

            // 5. Globales Vektorgleichgewicht als Invariante prüfen: sum(F_ext) + sum(F_reac) = 0
            double sumX = 0.0;
            double sumY = 0.0;

            for (int dof = 0; dof < model.TotalDofs; dof++)
            {
                double f = model.ExternalForces[dof];
                if (solution.ReactionForces.TryGetValue(dof, out double reac))
                {
                    f += reac; // Gleichgewicht: sum(F_ext + F_reac) = 0
                }

                if (dof % 2 == 0) sumX += f;
                else sumY += f;
            }

            solution.SumFx = sumX;
            solution.SumFy = sumY;

            return solution;
        }
    }
}
