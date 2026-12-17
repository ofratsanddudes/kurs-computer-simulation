using DiscreteEventSimulation.TrackA.Models;

namespace DiscreteEventSimulation.TrackA.Simulation
{
    /// <summary>Kennzahlen einer Auftragsklasse (oder aller Karosserien zusammen).</summary>
    public sealed record ClassStatistics
    {
        public long Arrived { get; init; }        // N_total (im Auswertefenster angekommen)
        public long Rejected { get; init; }       // N_rejected (Puffer voll)
        public long Served { get; init; }         // N_served (bis T_max fertig lackiert)

        public double BlockingProbability => Arrived > 0 ? (double)Rejected / Arrived : 0.0;   // P_Block
        public double EffectiveArrivalRate { get; init; }   // λ_eff = N_served / T

        public double MeanSystemTime { get; init; }         // W̄
        public double MeanWaitTime { get; init; }           // W̄_q
        public double MaxWaitTime { get; init; }

        public double MeanInSystem { get; init; }           // L̄ (zeitgewichtet)
        public double MeanInQueue { get; init; }            // L̄_q (zeitgewichtet)

        /// <summary>|L̄ − λ_eff·W̄| / L̄</summary>
        public double LittleErrorSystem => RelError(MeanInSystem, EffectiveArrivalRate * MeanSystemTime);

        /// <summary>|L̄_q − λ_eff·W̄_q| / L̄_q</summary>
        public double LittleErrorQueue => RelError(MeanInQueue, EffectiveArrivalRate * MeanWaitTime);

        internal static double RelError(double measured, double predicted)
            => measured > 0 ? Math.Abs(measured - predicted) / measured : 0.0;
    }

    public sealed record TracePoint(double Time, int InQueue, int BusyCabins);

    public sealed class PaintShopResult
    {
        public required PaintShopConfig Config { get; init; }
        public required int Seed { get; init; }

        /// <summary>Länge des Auswertefensters T = T_max − T_warm.</summary>
        public double ObservedTime => Config.Duration - Config.WarmUp;

        public required ClassStatistics Total { get; init; }
        public required ClassStatistics Express { get; init; }
        public required ClassStatistics Standard { get; init; }

        public required double[] CabinUtilization { get; init; }   // Anteil der Zeit, in der Kabine i belegt war
        public required int MaxQueueObserved { get; init; }
        public required long EventsProcessed { get; init; }

        /// <summary>Nur bei KeepBodies: alle fertig lackierten Karosserien im Auswertefenster.</summary>
        public required IReadOnlyList<CarBody> Bodies { get; init; }

        /// <summary>Nur bei TraceUntil &gt; 0: Zustand nach jedem Ereignis bis TraceUntil.</summary>
        public required IReadOnlyList<TracePoint> Trace { get; init; }

        /// <summary>
        /// Little mit naiv eingesetzter Brutto-Ankunftsrate λ statt λ_eff: |L̄ − λ·W̄| / L̄.
        /// Der Fehler ist λ/λ_eff − 1 ≈ P_Block / (1 − P_Block). Nicht exakt gleich, weil die im Lauf
        /// tatsächlich realisierte Ankunftsrate N_total/T zufällig etwas von λ abweicht.
        /// </summary>
        public double LittleErrorNaive => ClassStatistics.RelError(Total.MeanInSystem, Config.ArrivalRate * Total.MeanSystemTime);

        public ClassStatistics For(OrderClass c) => c == OrderClass.Express ? Express : Standard;
    }
}
