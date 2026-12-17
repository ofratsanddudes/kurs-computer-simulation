namespace DiscreteEventSimulation.TrackA.Models
{
    /// <summary>
    /// Parameter der Lackierstraße. Zeiteinheit: Stunden.
    /// Standardwerte laut Aufgabenblatt Track A (M/M/3/25 mit 20 % Express).
    /// </summary>
    public sealed record PaintShopConfig
    {
        public double ArrivalRate { get; init; } = 4.0;      // λ [Karosserien/h]
        public double ServiceRate { get; init; } = 1.5;      // μ je Kabine [Karosserien/h]
        public int Cabins { get; init; } = 3;                // c
        public int BufferCapacity { get; init; } = 25;       // K (nur Wartepuffer)
        public double ExpressShare { get; init; } = 0.20;    // Anteil Eilaufträge
        public double Duration { get; init; } = 50_000.0;    // T_max [h]
        public double WarmUp { get; init; } = 0.0;           // Aufwärmphase [h], wird nicht ausgewertet

        public bool KeepBodies { get; init; } = true;        // Einzelwerte für Histogramm/Tests speichern
        public double TraceUntil { get; init; } = 0.0;       // Pufferverlauf bis zu dieser Zeit mitschreiben

        /// <summary>Gesamtauslastung ρ = λ / (c·μ).</summary>
        public double Utilization => ArrivalRate / (Cabins * ServiceRate);

        public void Validate()
        {
            if (ArrivalRate <= 0) throw new ArgumentOutOfRangeException(nameof(ArrivalRate));
            if (ServiceRate <= 0) throw new ArgumentOutOfRangeException(nameof(ServiceRate));
            if (Cabins < 1) throw new ArgumentOutOfRangeException(nameof(Cabins));
            if (BufferCapacity < 0) throw new ArgumentOutOfRangeException(nameof(BufferCapacity));
            if (ExpressShare < 0 || ExpressShare > 1) throw new ArgumentOutOfRangeException(nameof(ExpressShare));
            if (WarmUp < 0 || Duration <= WarmUp) throw new ArgumentOutOfRangeException(nameof(Duration), "T_max muss größer als die Aufwärmphase sein.");
        }
    }
}
