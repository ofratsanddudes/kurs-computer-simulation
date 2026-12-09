using System;
using SFunctionSimulation.TrackA.Core;

namespace SFunctionSimulation.TrackA.Models
{
    /// <summary>
    /// Elektro-mechanisch-thermischer DC-Servomotor mit PID-Lageregelung, Anti-Windup und Derating.
    ///
    /// Zustandsvektor x (Dimension 5):
    ///   x[0] = i_A   Ankerstrom [A]
    ///   x[1] = omega Winkelgeschwindigkeit [rad/s]
    ///   x[2] = theta Drehwinkel [rad]
    ///   x[3] = x_i   I-Anteil des PID-Reglers [rad*s]
    ///   x[4] = T_Cu  Wicklungstemperatur [°C]
    ///
    /// Eingangsvektor u (Dimension 2):
    ///   u[0] = w      Soll-Drehwinkel [rad]
    ///   u[1] = M_last Störlastmoment [N*m]
    /// </summary>
    public class ThermalServoMotor : ISFunction
    {
        public const int IdxCurrent = 0, IdxOmega = 1, IdxTheta = 2, IdxIntegrator = 3, IdxTemperature = 4;

        // Elektromechanik (wie Stufe 1)
        public double RA20 { get; set; } = 2.0;     // Ankerwiderstand bei 20 °C [Ohm]
        public double LA { get; set; } = 0.05;      // [H]
        public double Km { get; set; } = 0.1;       // [N*m/A]
        public double Ke { get; set; } = 0.1;       // [V*s/rad]
        public double J { get; set; } = 0.005;      // [kg*m^2]
        public double D { get; set; } = 0.001;      // [N*m*s/rad]

        // Thermik (A.2)
        public double AlphaCu { get; set; } = 0.00393; // Temperaturkoeffizient Kupfer [1/K]
        public double Cth { get; set; } = 1.5;         // Wärmekapazität Wicklung [J/K]
        public double Rth { get; set; } = 2.0;         // Wärmewiderstand Wicklung -> Umgebung [K/W]
        public double TAmb { get; set; } = 20.0;       // Umgebungstemperatur [°C]

        public PidController Pid { get; } = new PidController();
        public ThermalDerating Derating { get; } = new ThermalDerating();

        /// <summary>Thermisches Derating der Stellspannung aktiv (A.3).</summary>
        public bool DeratingEnabled { get; set; } = true;

        /// <summary>
        /// false: R_A bleibt konstant R_A20 (für den analytischen Grenzfall), T_Cu wird trotzdem integriert.
        /// </summary>
        public bool TemperatureDependentResistance { get; set; } = true;

        /// <summary>
        /// Gesetzt: Regler überbrückt, konstante Klemmenspannung (Spannungssprung ohne Regler, für Validierung).
        /// </summary>
        public double? OpenLoopVoltage { get; set; }

        public int StateDimension => 5;
        public int InputDimension => 2;
        public int OutputDimension => 11;

        public static double[] InitialState(double tAmb = 20.0) => new double[] { 0.0, 0.0, 0.0, 0.0, tAmb };

        /// <summary>R_A(T_Cu) = R_A20 * (1 + alpha_Cu * (T_Cu - 20 °C))</summary>
        public double ResistanceAt(double tCu)
            => TemperatureDependentResistance ? RA20 * (1.0 + AlphaCu * (tCu - 20.0)) : RA20;

        /// <summary>Aktuell zulässige Stellspannung u_max(T_Cu).</summary>
        public double VoltageLimitAt(double tCu)
            => DeratingEnabled ? Derating.MaxVoltage(tCu) : Derating.UNominal;

        /// <summary>
        /// Regelgesetz + Sättigung, gemeinsam genutzt von Derivatives und Outputs (keine doppelte Logik).
        /// </summary>
        private void EvaluateController(double[] x, double[] u,
            out double e, out double uA, out double uRaw, out double uMax)
        {
            double theta = x[IdxTheta];
            double omega = x[IdxOmega];
            double xi = x[IdxIntegrator];
            double tCu = x[IdxTemperature];

            e = u[0] - theta;                 // Regelfehler
            double eDot = -omega;             // stückweise konstanter Sollwert
            uMax = VoltageLimitAt(tCu);       // Derating: Grenze hängt von T_Cu ab

            // nur für Tests: fester Spannungssprung ohne Regler
            if (OpenLoopVoltage.HasValue)
            {
                uRaw = OpenLoopVoltage.Value;
                uA = OpenLoopVoltage.Value;
                return;
            }

            Pid.ComputeControl(e, eDot, xi, -uMax, uMax, out uA, out uRaw);   // PID + Begrenzung auf ±u_max(T)
        }

        public double[] ComputeDerivatives(double t, double[] x, double[] u)
        {
            double iA = x[IdxCurrent];
            double omega = x[IdxOmega];
            double tCu = x[IdxTemperature];
            double mLoad = u[1];

            EvaluateController(x, u, out double e, out double uA, out double uRaw, out double uMax);

            // Anti-Windup mit der aktuellen (gederateten) Grenze
            double dxi = OpenLoopVoltage.HasValue ? 0.0 : Pid.ComputeIntegratorDerivative(e, uRaw, -uMax, uMax);

            double rA = ResistanceAt(tCu);

            // Elektrisch:  L_A * di/dt = u_A - R_A(T) * i_A - k_e * omega
            double diA = (uA - rA * iA - Ke * omega) / LA;

            // Mechanisch:  J * domega/dt = k_m * i_A - d * omega - M_last
            double dOmega = (Km * iA - D * omega - mLoad) / J;

            // Kinematik
            double dTheta = omega;

            // Thermisch: C_th * dT/dt = P_V - (T - T_amb) / R_th,  P_V = R_A(T) * i_A^2
            double pLoss = rA * iA * iA;
            double dT = (pLoss - (tCu - TAmb) / Rth) / Cth;

            return new double[] { diA, dOmega, dTheta, dxi, dT };
        }

        /// <summary>
        /// y[0] theta, y[1] omega, y[2] i_A, y[3] u_A, y[4] u_raw, y[5] x_i,
        /// y[6] T_Cu, y[7] u_max(T), y[8] P_V, y[9] R_A(T), y[10] Regelfehler e
        /// </summary>
        public double[] ComputeOutputs(double t, double[] x, double[] u)
        {
            EvaluateController(x, u, out double e, out double uA, out double uRaw, out double uMax);
            double tCu = x[IdxTemperature];
            double rA = ResistanceAt(tCu);
            double iA = x[IdxCurrent];

            return new double[]
            {
                x[IdxTheta], x[IdxOmega], iA, uA, uRaw, x[IdxIntegrator],
                tCu, uMax, rA * iA * iA, rA, e
            };
        }

        /// <summary>
        /// Analytische Leerlaufdrehzahl bei konstantem R_A (Stufe-1-Grenzfall):
        /// omega_inf = k_m * u_A / (R_A * d + k_m * k_e)
        /// </summary>
        public double TheoreticalIdleSpeed(double uA) => Km * uA / (RA20 * D + Km * Ke);
    }
}
