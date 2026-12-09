using System;

namespace SFunctionSimulation.Models
{
    /// <summary>
    /// PID-Regler mit Stellgrößenbegrenzung und Anti-Windup Clamping (Conditional Integration).
    /// Der I-Zustand x_i liegt NICHT im Regler, sondern im Zustandsvektor des Modells,
    /// damit er vom ODE-Solver (RK4) mitintegriert wird.
    /// </summary>
    public class PidController
    {
        public double Kp { get; set; } = 15.0;
        public double Ki { get; set; } = 25.0;
        public double Kd { get; set; } = 1.2;

        public double UMin { get; set; } = -24.0;
        public double UMax { get; set; } = +24.0;

        public bool AntiWindupEnabled { get; set; } = true;

        /// <summary>
        /// u_raw = Kp*e + Ki*x_i + Kd*e_dot,  u_sat = clamp(u_raw, UMin, UMax)
        /// </summary>
        public void ComputeControl(double e, double eDot, double xi, out double uSat, out double uRaw)
        {
            uRaw = Kp * e + Ki * xi + Kd * eDot;
            uSat = Math.Clamp(uRaw, UMin, UMax);
        }

        /// <summary>
        /// dx_i/dt = 0, wenn gesättigt UND e*u_raw &gt; 0 (Fehler treibt weiter in die Sättigung),
        /// sonst dx_i/dt = e.
        /// </summary>
        public double ComputeIntegratorDerivative(double e, double uRaw)
        {
            bool isSaturated = uRaw > UMax || uRaw < UMin;
            bool drivesDeeper = e * uRaw > 0.0;

            if (AntiWindupEnabled && isSaturated && drivesDeeper)
            {
                return 0.0; // Integration anhalten
            }
            return e;       // normale Integration (auch zum Herausführen aus der Sättigung)
        }
    }
}
