using System;

namespace SFunctionSimulation.TrackA.Models
{
    /// <summary>
    /// Thermisches Derating (A.3): Über T_warn wird die zulässige Stellspannung linear abgesenkt,
    /// ab T_crit bleibt sie auf dem reduzierten Wert.
    ///   T &lt;= 80 °C:        u_max = 24 V
    ///   80 °C &lt; T &lt; 120 °C: u_max = 24 V - 12 V * (T - 80) / 40
    ///   T &gt;= 120 °C:       u_max = 12 V
    /// </summary>
    public class ThermalDerating
    {
        public double UNominal { get; set; } = 24.0;  // [V]
        public double UReduced { get; set; } = 12.0;  // [V]
        public double TWarn { get; set; } = 80.0;     // [°C]
        public double TCrit { get; set; } = 120.0;    // [°C]

        public double MaxVoltage(double tCu)
        {
            if (tCu <= TWarn) return UNominal;
            if (tCu >= TCrit) return UReduced;
            double ratio = (tCu - TWarn) / (TCrit - TWarn);
            return UNominal - (UNominal - UReduced) * ratio;
        }
    }
}
