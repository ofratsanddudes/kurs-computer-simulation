using HybridZeroCrossing.TrackA.Hybrid;
using HybridZeroCrossing.TrackA.Models;
using HybridZeroCrossing.TrackA.Plc;

namespace HybridZeroCrossing.TrackA.Simulation
{
    /// <summary>Ein Punkt der kontinuierlichen Telemetrie (am Ende jedes Solver-Schritts).</summary>
    public readonly record struct TracePoint(double Time, double X, double V, double P1, double P2, PistonMode Mode);

    /// <summary>Ein SPS-Takt: abgetastete Werte (ZOH) und Zustand der Schrittkette nach dem Zyklus.</summary>
    public readonly record struct PlcSample(double Time, double XZoh, bool S0, bool S1, PlcStep Step, ValvePosition Valve);

    /// <summary>
    /// Virtuelle Inbetriebnahme: kontinuierliches Pneumatikmodell (hybrider Solver) + SPS im festen Takt.
    /// </summary>
    public sealed class CylinderSimulation
    {
        public CylinderParameters Parameters { get; }
        public PneumaticCylinderModel Model { get; }
        public PlcStepChain Plc { get; } = new();
        public HybridSolver Solver { get; } = new();

        public double SolverStep { get; }   // globales Integrationsraster dt [s]
        public double PlcPeriod { get; }    // T_SPS [s]

        /// <summary>true: Takt-Klemmung über Math.Min. false: SPS erst am Schrittende (Vergleich, Leitfrage 2).</summary>
        public bool ClampSampleTime { get; set; } = true;

        public double Time { get; private set; }
        public double[] State { get; private set; }

        // Zero-Order Hold: zuletzt abgetastete Werte, bis zum nächsten Takt konstant
        public double XZoh { get; private set; }
        public bool S0Zoh { get; private set; }
        public bool S1Zoh { get; private set; }

        private long _nextSampleIndex;                                  // k des nächsten Takts
        public double NextSampleTime => _nextSampleIndex * PlcPeriod;  // Soll-Raster k · T_SPS
        public int SampleCount { get; private set; }
        public double MaxSampleTimeError { get; private set; }

        /// <summary>Größte Überschreitung der Anschläge [m].</summary>
        public double MaxOvershoot { get; private set; }

        public List<TracePoint> Trace { get; } = new();
        public List<PlcSample> PlcTrace { get; } = new();
        public List<HybridEvent> Events { get; } = new();

        /// <summary>Zeitpunkte, an denen die SPS das Ventil umgeschaltet hat.</summary>
        public List<(double Time, ValvePosition Valve)> ValveSwitches { get; } = new();

        public CylinderSimulation(CylinderParameters? parameters = null, double solverStep = 0.003, double plcPeriod = 0.01)
        {
            Parameters = parameters ?? new CylinderParameters();
            Model = new PneumaticCylinderModel(Parameters);
            SolverStep = solverStep;
            PlcPeriod = plcPeriod;
            State = Model.InitialState();
            XZoh = State[0];
            Record();
            SampleAt(0.0); // erster SPS-Takt bei t = 0
        }

        /// <summary>Simuliert <paramref name="steps"/> Solver-Schritte der Länge SolverStep.</summary>
        public void AdvanceSteps(int steps)
        {
            for (int k = 0; k < steps; k++)
            {
                Step();
            }
        }

        /// <summary>Simuliert mindestens die Dauer <paramref name="duration"/> (ganze Solver-Schritte).</summary>
        public void Advance(double duration)
        {
            AdvanceSteps((int)Math.Ceiling(duration / SolverStep - 1e-9));
        }

        private void Step()
        {
            double tCur = Time;
            double remaining = SolverStep;

            if (!ClampSampleTime)
            {
                // Vergleich ohne Klemmung: voller Schritt, der fällige Takt wird erst am Schrittende ausgeführt
                State = Solver.Step(Model, tCur, State, remaining, Events);
                tCur += remaining;
                TrackOvershoot();
                if (tCur >= NextSampleTime - 1e-9) SampleAt(tCur);
                Time = tCur;
                Record();
                return;
            }

            // DiscreteSampleTime: dt_step = min(dt, t_next - t), am Takt ZOH + SPS, dann Restschritt
            while (remaining > 1e-12)
            {
                double timeStep = Math.Min(remaining, NextSampleTime - tCur);
                if (timeStep < 0.0) timeStep = 0.0;

                if (timeStep > 0.0)
                {
                    State = Solver.Step(Model, tCur, State, timeStep, Events);
                }
                tCur += timeStep;
                remaining -= timeStep;
                TrackOvershoot();

                if (Math.Abs(tCur - NextSampleTime) < 1e-9)
                {
                    SampleAt(tCur);
                }
            }

            Time = tCur;
            Record();
        }

        /// <summary>Ein SPS-Takt: ZOH der Messwerte, Schrittkette, Ventilausgang.</summary>
        private void SampleAt(double t)
        {
            MaxSampleTimeError = Math.Max(MaxSampleTimeError, Math.Abs(t - NextSampleTime));

            // Zero-Order Hold der Sensorwerte
            XZoh = State[0];
            S0Zoh = State[0] <= Parameters.SensorWindow;
            S1Zoh = State[0] >= Parameters.Stroke - Parameters.SensorWindow;

            ValvePosition before = Plc.Valve;
            Plc.Cycle(S0Zoh, S1Zoh);
            Model.Valve = Plc.Valve; // Ausgang wirkt bis zum nächsten Takt auf die Kammern
            if (Plc.Valve != before)
            {
                ValveSwitches.Add((t, Plc.Valve));
            }

            PlcTrace.Add(new PlcSample(t, XZoh, S0Zoh, S1Zoh, Plc.Step, Plc.Valve));
            SampleCount++;
            _nextSampleIndex++;
            while (NextSampleTime <= t + 1e-9) _nextSampleIndex++; // ohne Klemmung: übersprungene Takte
        }

        private void TrackOvershoot()
        {
            double over = Math.Max(-State[0], State[0] - Parameters.Stroke);
            if (over > MaxOvershoot) MaxOvershoot = over;
        }

        private void Record()
        {
            Trace.Add(new TracePoint(Time, State[0], State[1], State[2], State[3], Model.Mode));
        }
    }
}
