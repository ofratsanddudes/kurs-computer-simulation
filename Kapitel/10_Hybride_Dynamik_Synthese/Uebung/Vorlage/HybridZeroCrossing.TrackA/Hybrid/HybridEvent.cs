namespace HybridZeroCrossing.TrackA.Hybrid
{
    public enum HybridEventKind
    {
        Impact,       // Anschlagstoß v+ = -e * v-
        Stick,        // Zeno-Schutz: Übergang in Endlagen-Haftung
        Release       // Losbrechen aus der Haftung
    }

    /// <summary>Protokolleintrag eines diskreten Events (für Telemetrie, Energieanalyse und Tests).</summary>
    public sealed record HybridEvent(
        double Time,
        HybridEventKind Kind,
        string Location,          // "links" / "rechts"
        double VelocityBefore,    // v- [m/s]
        double VelocityAfter,     // v+ [m/s]
        double Residual,          // |z(t*)| am gefundenen Schaltpunkt
        string Reason)
    {
        /// <summary>Kinetisches Energieverhältnis E+/E- (beim Stoß theoretisch e^2).</summary>
        public double EnergyRatio =>
            VelocityBefore == 0.0 ? 0.0 : (VelocityAfter * VelocityAfter) / (VelocityBefore * VelocityBefore);
    }
}
