using System;
using System.Collections.Generic;
using System.Linq;
using SFunctionSimulation.TrackA.Models;
using SFunctionSimulation.TrackA.Solvers;

namespace SFunctionSimulation.TrackA.Analysis
{
    public class SimulationSettings
    {
        public SolverType Solver { get; set; } = SolverType.RungeKutta4;
        public double StepSize { get; set; } = 0.0005;   // h [s]
        public double EndTime { get; set; } = 8.0;       // [s]
        public double Setpoint { get; set; } = 2.0;      // w [rad]
        public LoadProfile Load { get; set; } = LoadProfile.MultiStage();
        public bool AntiWindup { get; set; } = true;
        public bool Derating { get; set; } = true;

        public SimulationSettings Clone() => (SimulationSettings)MemberwiseClone();
    }

    /// <summary>Zeitverläufe eines Simulationslaufs (ein Eintrag pro Zeitschritt).</summary>
    public class SimulationTrace
    {
        public List<double> Time { get; } = new();
        public List<double> Setpoint { get; } = new();
        public List<double> Theta { get; } = new();
        public List<double> Omega { get; } = new();
        public List<double> Current { get; } = new();
        public List<double> Voltage { get; } = new();
        public List<double> RawVoltage { get; } = new();
        public List<double> Integrator { get; } = new();
        public List<double> Temperature { get; } = new();
        public List<double> VoltageLimit { get; } = new();
        public List<double> PowerLoss { get; } = new();
        public List<double> LoadTorque { get; } = new();

        public bool Diverged { get; set; }
        public double DivergenceTime { get; set; } = double.NaN;

        public double MaxTemperature => Temperature.Max();
        public double MaxAbsIntegrator => Integrator.Max(Math.Abs);

        /// <summary>Erster Zeitpunkt mit T_Cu &gt; Schwelle, NaN wenn nie erreicht.</summary>
        public double TimeTemperatureExceeds(double threshold)
        {
            int i = Temperature.FindIndex(v => v > threshold);
            return i < 0 ? double.NaN : Time[i];
        }

        /// <summary>Größte Verletzung |u_A| - u_max(T) (muss &lt;= 0 sein).</summary>
        public double MaxVoltageLimitViolation()
            => Voltage.Zip(VoltageLimit, (uA, uMax) => Math.Abs(uA) - uMax).Max();
    }

    public static class SimulationRunner
    {
        public static ThermalServoMotor CreateMotor(SimulationSettings s)
        {
            var motor = new ThermalServoMotor { DeratingEnabled = s.Derating };
            motor.Pid.AntiWindupEnabled = s.AntiWindup;
            return motor;
        }

        /// <summary>
        /// Simuliert den geregelten Motor mit dem gewählten Solver.
        /// Bricht bei numerischer Divergenz (NaN/Inf oder |x| &gt; 1e6) ab.
        /// </summary>
        public static SimulationTrace Run(SimulationSettings s, ThermalServoMotor? motor = null)
        {
            motor ??= CreateMotor(s);
            var trace = new SimulationTrace();

            double h = s.StepSize;
            int steps = (int)Math.Round(s.EndTime / h);              // Anzahl Zeitschritte
            double[] x = ThermalServoMotor.InitialState(motor.TAmb);  // Start: alles 0, T_Cu = 20 °C
            double[] u = new double[2];

            for (int k = 0; k <= steps; k++)
            {
                double t = k * h;
                u[0] = s.Setpoint;                 // Sollwinkel
                u[1] = s.Load.TorqueAt(t);         // Störlast aus dem Lastprofil

                // Messwerte speichern
                double[] y = motor.ComputeOutputs(t, x, u);
                trace.Time.Add(t);
                trace.Setpoint.Add(u[0]);
                trace.Theta.Add(y[0]);
                trace.Omega.Add(y[1]);
                trace.Current.Add(y[2]);
                trace.Voltage.Add(y[3]);
                trace.RawVoltage.Add(y[4]);
                trace.Integrator.Add(y[5]);
                trace.Temperature.Add(y[6]);
                trace.VoltageLimit.Add(y[7]);
                trace.PowerLoss.Add(y[8]);
                trace.LoadTorque.Add(u[1]);

                if (k == steps) break;

                // ein Zeitschritt mit Euler / Heun / RK4
                x = OdeSolver.Step(s.Solver, motor, t, x, u, h);

                // Rechnung explodiert -> abbrechen
                if (x.Any(v => !double.IsFinite(v) || Math.Abs(v) > 1e6))
                {
                    trace.Diverged = true;
                    trace.DivergenceTime = t + h;
                    break;
                }
            }
            return trace;
        }
    }
}
