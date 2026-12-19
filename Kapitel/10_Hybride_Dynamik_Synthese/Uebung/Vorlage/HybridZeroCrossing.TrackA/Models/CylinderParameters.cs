namespace HybridZeroCrossing.TrackA.Models
{
    /// <summary>Parameter des pneumatischen Taktvorschubs (Werte aus dem Aufgabenblatt, Track A).</summary>
    public sealed class CylinderParameters
    {
        public double Mass { get; set; } = 2.5;                 // m [kg]
        public double AreaPiston { get; set; } = 2.0e-3;        // A1 [m²] (Kolbenseite, Kammer 1)
        public double AreaRod { get; set; } = 1.8e-3;           // A2 [m²] (Stangenseite, Kammer 2)
        public double Stroke { get; set; } = 0.3;               // L = x_max [m], x_min = 0

        public double SupplyPressure { get; set; } = 6.0e5;     // p0 [Pa]
        public double AmbientPressure { get; set; } = 1.0e5;    // p_amb [Pa]
        public double PressureTimeConstant { get; set; } = 0.05;// tau [s]

        public double Damping { get; set; } = 20.0;             // d [N·s/m]
        public double CoulombFriction { get; set; } = 40.0;     // F_Coulomb [N] (Gleitreibung)
        public double StaticFriction { get; set; } = 80.0;      // F_Haft [N] (Losbrechkraft in der Endlage)

        public double Restitution { get; set; } = 0.30;         // e am Metallanschlag
        public double ZenoVelocity { get; set; } = 0.015;       // eps_v [m/s]
        public double SensorWindow { get; set; } = 0.001;       // Schaltfenster S0/S1 [m]

        /// <summary>Kopie mit <paramref name="factor"/>-fachem Versorgungsdruck (Stresstest der Leitfrage 1).</summary>
        public CylinderParameters WithSupplyFactor(double factor)
        {
            var copy = (CylinderParameters)MemberwiseClone();
            copy.SupplyPressure = factor * SupplyPressure;
            return copy;
        }
    }
}
