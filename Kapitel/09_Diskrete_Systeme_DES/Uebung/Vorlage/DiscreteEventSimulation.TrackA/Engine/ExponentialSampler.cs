namespace DiscreteEventSimulation.TrackA.Engine
{
    /// <summary>
    /// Exponentialverteilte Zufallszeiten über die Inversionsmethode:
    /// F(τ) = 1 − e^(−λτ) = U  ⇒  τ = −ln(1 − U) / λ
    /// </summary>
    public static class ExponentialSampler
    {
        /// <summary>
        /// Inverse Verteilungsfunktion. U aus [0, 1) wie von Random.NextDouble():
        /// 1 − U liegt in (0, 1], ln(0) kann also nicht auftreten.
        /// </summary>
        public static double Inverse(double u, double rate)
        {
            if (rate <= 0.0) throw new ArgumentOutOfRangeException(nameof(rate), "Rate muss positiv sein.");
            if (u < 0.0 || u >= 1.0) throw new ArgumentOutOfRangeException(nameof(u), "U muss in [0, 1) liegen.");
            return -Math.Log(1.0 - u) / rate;
        }

        /// <summary>
        /// Zieht eine Zeit aus Exp(rate). Jede Replikation hat ihre eigene Random-Instanz,
        /// dadurch ist das thread-sicher (System.Random selbst ist es nicht).
        /// </summary>
        public static double Sample(System.Random rnd, double rate) => Inverse(rnd.NextDouble(), rate);
    }
}
