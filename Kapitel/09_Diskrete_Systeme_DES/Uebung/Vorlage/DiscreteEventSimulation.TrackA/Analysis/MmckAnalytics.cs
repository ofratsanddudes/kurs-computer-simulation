namespace DiscreteEventSimulation.TrackA.Analysis
{
    /// <summary>Stationäre Kennzahlen des M/M/c/K-Systems (K = Wartepuffer, N = c + K Plätze).</summary>
    public sealed record MmckValues(
        double P0, double BlockingProbability, double EffectiveArrivalRate,
        double MeanInSystem, double MeanInQueue, double MeanSystemTime, double MeanWaitTime,
        double CabinUtilization);

    public static class MmckAnalytics
    {
        /// <summary>
        /// Geburts-Todes-Prozess mit λ_n = λ (n &lt; N) und μ_n = min(n, c)·μ:
        /// p_n = p_0 · Π λ/μ_i. Rekursiv berechnet, damit keine Fakultäten überlaufen.
        /// P_Block = p_N (PASTA: Poisson-Ankünfte sehen die Zeitmittelwerte).
        /// </summary>
        public static MmckValues Compute(double lambda, double mu, int c, int bufferCapacity)
        {
            if (lambda <= 0 || mu <= 0 || c < 1 || bufferCapacity < 0) throw new ArgumentOutOfRangeException();
            int n = c + bufferCapacity;
            double a = lambda / mu;

            var p = new double[n + 1];
            p[0] = 1.0;
            for (int k = 1; k <= n; k++)
                p[k] = p[k - 1] * a / Math.Min(k, c);
            double sum = p.Sum();
            for (int k = 0; k <= n; k++) p[k] /= sum;

            double L = 0, Lq = 0;
            for (int k = 0; k <= n; k++)
            {
                L += k * p[k];
                if (k > c) Lq += (k - c) * p[k];
            }

            double pBlock = p[n];
            double lambdaEff = lambda * (1.0 - pBlock);
            return new MmckValues(
                P0: p[0],
                BlockingProbability: pBlock,
                EffectiveArrivalRate: lambdaEff,
                MeanInSystem: L,
                MeanInQueue: Lq,
                MeanSystemTime: L / lambdaEff,          // Little
                MeanWaitTime: Lq / lambdaEff,
                CabinUtilization: lambdaEff / (c * mu)); // belegte Kabinen / c
        }

        /// <summary>Erlang-C: Wahrscheinlichkeit, im unbegrenzten M/M/c warten zu müssen (ρ &lt; 1).</summary>
        public static double ErlangC(double lambda, double mu, int c)
        {
            double a = lambda / mu, rho = a / c;
            if (rho >= 1.0) return double.NaN;
            double term = 1.0, sum = 1.0;               // a^k / k!
            for (int k = 1; k < c; k++) { term *= a / k; sum += term; }
            double last = term * a / c / (1.0 - rho);   // a^c / c! · 1/(1−ρ)
            return last / (sum + last);
        }

        /// <summary>
        /// Näherung für die Wartezeiten bei nicht-unterbrechender Priorität (Cobham, M/M/c, K = ∞):
        /// W_q,k = (C / (cμ)) / ((1 − σ_(k−1)) (1 − σ_k)), σ_k = Σ_(i≤k) λ_i / (cμ).
        /// Gilt nur für unbegrenzten Puffer. Bei K = 25 passt sie für Express gut, überschätzt aber
        /// Standard deutlich: Abgewiesen werden genau die Ankünfte, die am längsten warten würden.
        /// </summary>
        public static (double Express, double Standard) PriorityWaitTimes(double lambda, double mu, int c, double expressShare)
        {
            double C = ErlangC(lambda, mu, c);
            if (double.IsNaN(C)) return (double.NaN, double.NaN);
            double w0 = C / (c * mu);
            double s1 = expressShare * lambda / (c * mu);
            double s2 = lambda / (c * mu);
            return (w0 / (1.0 - s1), w0 / ((1.0 - s1) * (1.0 - s2)));
        }
    }
}
