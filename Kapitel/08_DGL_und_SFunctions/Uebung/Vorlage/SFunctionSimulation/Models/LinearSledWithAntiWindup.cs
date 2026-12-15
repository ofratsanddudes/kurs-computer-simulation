using System;
using SFunctionSimulation.Core;

namespace SFunctionSimulation.Models
{
    /// <summary>
    /// Modell eines 1D-Linearschlittens (Masse-Dämpfer-Strecke) mit PID-Positionsregelung
    /// inklusive umschaltbarem Anti-Windup Clamping (Conditional Integration).
    /// 
    /// Bewegungsgleichung: m * x'' + d * x' = u - F_stör
    /// 
    /// Zustandsvektor x (Dimension 3):
    ///   x[0] = x   (Position in m)
    ///   x[1] = v   (Geschwindigkeit in m/s)
    ///   x[2] = x_i (I-Anteil des PID-Reglers in m*s)
    /// 
    /// Eingangsvektor u (Dimension 2):
    ///   u[0] = w      (Sollposition in m)
    ///   u[1] = F_stör (Externe Störkraft in N)
    /// </summary>
    public class LinearSledWithAntiWindup : ISFunction
    {
        // Physikalische Streckenparameter (1D-Linearschlitten)
        public double Mass { get; set; } = 1.0;     // Masse m [kg]
        public double Damping { get; set; } = 2.0;  // Viskose Dämpfung d [N*s/m]

        // PID-Reglerparameter
        public double Kp { get; set; } = 18.0;
        public double Ki { get; set; } = 12.0;
        public double Kd { get; set; } = 4.5;

        // Stellkraftbegrenzung des Aktors
        public double UMin { get; set; } = -3.0;    // [N]
        public double UMax { get; set; } = +3.0;    // [N]

        // Flag zur Aktivierung von Anti-Windup Clamping
        public bool AntiWindupEnabled { get; set; } = true;

        public int StateDimension => 3;
        public int InputDimension => 2;
        public int OutputDimension => 6;

        /// <summary>
        /// Berechnet die Zeitableitungen dx/dt für den ODE-Solver.
        /// </summary>
        public double[] ComputeDerivatives(double t, double[] x, double[] u)
        {
            double pos = x[0];
            double vel = x[1];
            double xi = x[2];

            double wTarget = u[0];
            double fDisturbance = u[1];

            // 1. Regelfehler und Ableitung (D-Anteil auf Regelfehler)
            double e = wTarget - pos;
            double eDot = -vel; // Da d(wTarget)/dt = 0 für stückweise konstanten Sollwert

            // 2. Ungesättigte Rohstellkraft
            double uRaw = Kp * e + Ki * xi + Kd * eDot;

            // 3. Sättigung (Aktorbegrenzung)
            double uSat = Math.Clamp(uRaw, UMin, UMax);

            // 4. Anti-Windup Clamping Kriterium:
            // Sättigung aktiv: uRaw > UMax oder uRaw < UMin
            // Regelfehler treibt noch tiefer in die Sättigung: e * uRaw > 0
            bool isSaturated = (uRaw > UMax) || (uRaw < UMin);
            bool sameSign = (e * uRaw) > 0.0;

            double dxi_dt;
            if (AntiWindupEnabled && isSaturated && sameSign)
            {
                // Clamping: Integration des I-Anteils anhalten
                dxi_dt = 0.0;
            }
            else
            {
                // Standard-Integration
                dxi_dt = e;
            }

            // 5. Physikalische DGLs (1D-Linearschlitten)
            // Kinematik: dx/dt = v
            double dx_dt = vel;

            // Dynamik: m * dv/dt = u - d * v - F_stör
            double dv_dt = (uSat - Damping * vel - fDisturbance) / Mass;

            return new double[] { dx_dt, dv_dt, dxi_dt };
        }

        /// <summary>
        /// Berechnet die Systemausgänge für Telemetrie und Visualisierung:
        /// y[0] = x     (Position in m)
        /// y[1] = v     (Geschwindigkeit in m/s)
        /// y[2] = x_i   (Integrator in m*s)
        /// y[3] = u     (Stellkraft gesättigt in N)
        /// y[4] = u_raw (Rohstellkraft ungesättigt in N)
        /// y[5] = e     (Regelfehler in m)
        /// </summary>
        public double[] ComputeOutputs(double t, double[] x, double[] u)
        {
            double pos = x[0];
            double vel = x[1];
            double xi = x[2];

            double wTarget = u[0];
            double e = wTarget - pos;
            double eDot = -vel;
            double uRaw = Kp * e + Ki * xi + Kd * eDot;
            double uSat = Math.Clamp(uRaw, UMin, UMax);

            return new double[] { pos, vel, xi, uSat, uRaw, e };
        }

        /// <summary>
        /// Stationäre Endgeschwindigkeit im offenen Kreis bei konstanter Antriebskraft u_0 (F_stör = 0):
        /// v_inf = u_0 / d
        /// </summary>
        public static double TheoreticalTerminalVelocity(double uConst, double damping)
        {
            return uConst / damping;
        }

        // TODO [Stufe 1 - Aufgabe 1.2]:
        // Extrahieren Sie die PID- und Clamping-Logik (Zeilen 55-82) in eine eigenständige,
        // wiederverwendbare Klasse Models/PidController.cs!

        // TODO [Stufe 2 - Track A (Linearschlitten & Lastprofil)]:
        // Nutzen Sie PidController im LinearSledWithAntiWindup, testen Sie mehrstufige Sollwertsprünge
        // sowie externe Störkräfte u[1] und vergleichen Sie Euler (RK1), Heun (RK2) und RK4!

        // TODO [Stufe 2 - Track B (1D-Drohnen-/Lander-Höhenregelung)]:
        // Erstellen Sie im Ordner Models/ eine neue ISFunction-Klasse DroneLanderModel mit:
        //   - 3 Zuständen: x[0] = z (Höhe in m), x[1] = vz (Vertikalgeschwindigkeit in m/s), x[2] = xi
        //   - Bewegungsgleichung: m * dvz/dt = F_Schub - m * g - d * vz + F_wind
        //   - Asymmetrischer Schubbegrenzung F_Schub in [0, F_max] und Ihrem PidController aus Stufe 1!
    }
}
