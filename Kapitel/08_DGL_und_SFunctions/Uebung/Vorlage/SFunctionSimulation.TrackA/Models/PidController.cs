using System;

namespace SFunctionSimulation.TrackA.Models
{
    /// <summary>
    /// PID-Regler mit Stellgrößenbegrenzung und Anti-Windup Clamping (Conditional Integration),
    /// übernommen aus Stufe 1. Neu für Track A: Überladungen mit variablen Grenzen,
    /// damit das thermische Derating u_max(T_Cu) ohne Seiteneffekte durchgereicht werden kann.
    /// </summary>
    public class PidController
    {
        public double Kp { get; set; } = 15.0;
        public double Ki { get; set; } = 25.0;
        public double Kd { get; set; } = 1.2;

        public double UMin { get; set; } = -24.0;
        public double UMax { get; set; } = +24.0;

        public bool AntiWindupEnabled { get; set; } = true;

        public void ComputeControl(double e, double eDot, double xi, out double uSat, out double uRaw)
            => ComputeControl(e, eDot, xi, UMin, UMax, out uSat, out uRaw);

        /// <summary>u_raw = Kp*e + Ki*x_i + Kd*e_dot,  u_sat = clamp(u_raw, uMin, uMax)</summary>
        public void ComputeControl(double e, double eDot, double xi, double uMin, double uMax,
                                   out double uSat, out double uRaw)
        {
            uRaw = Kp * e + Ki * xi + Kd * eDot;
            uSat = Math.Clamp(uRaw, uMin, uMax);
        }

        public double ComputeIntegratorDerivative(double e, double uRaw)
            => ComputeIntegratorDerivative(e, uRaw, UMin, UMax);

        /// <summary>
        /// dx_i/dt = 0, wenn gesättigt UND e*u_raw &gt; 0, sonst e.
        /// Mit den aktuellen (ggf. gederateten) Grenzen -> Clamping reagiert sofort auf das Derating.
        /// </summary>
        public double ComputeIntegratorDerivative(double e, double uRaw, double uMin, double uMax)
        {
            bool isSaturated = uRaw > uMax || uRaw < uMin;
            bool drivesDeeper = e * uRaw > 0.0;

            if (AntiWindupEnabled && isSaturated && drivesDeeper)
            {
                return 0.0;
            }
            return e;
        }
    }
}
