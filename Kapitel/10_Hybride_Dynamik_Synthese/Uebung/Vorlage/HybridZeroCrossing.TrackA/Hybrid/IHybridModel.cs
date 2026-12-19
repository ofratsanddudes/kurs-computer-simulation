namespace HybridZeroCrossing.TrackA.Hybrid
{
    /// <summary>
    /// Hybrides Modell mit mehreren Zero-Crossing-Funktionen z_i(x).
    /// Konvention: z_i > 0 bedeutet "kein Event", ein Übergang z_i > 0 -> z_i &lt;= 0 löst Event i aus.
    /// Inaktive Funktionen (z. B. Anschläge, während der Kolben haftet) liefern konstant +1.
    /// </summary>
    public interface IHybridModel
    {
        /// <summary>Kontinuierliche Flussphase dx/dt = f_m(x) im aktuellen diskreten Modus m.</summary>
        double[] Derivatives(double t, double[] x);

        /// <summary>Alle Zero-Crossing-Funktionen z_i(x) des aktuellen Modus.</summary>
        double[] Indicators(double[] x);

        /// <summary>Diskreter Reset x+ = g_i(x-) am exakt gefundenen Schaltpunkt t*.</summary>
        HybridEvent HandleEvent(int index, double t, double[] x, double residual);

        /// <summary>
        /// Schrittbeginn genau auf der Schaltfläche (|z_i| &lt;= eps) und Schrittende dahinter (z_i &lt; 0):
        /// Es gibt keinen Vorzeichenwechsel, den die Bisektion eingrenzen könnte (z. B. Rückprall kürzer
        /// als ein Schritt = Zeno-Chattering, oder Losbrech-Bedingung schon zu Schrittbeginn erfüllt).
        /// </summary>
        HybridEvent HandleBoundaryStart(int index, double t, double[] x);
    }
}
