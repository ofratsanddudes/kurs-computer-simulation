using System.Diagnostics;

namespace HybridZeroCrossing.TrackA.Simulation
{
    /// <summary>
    /// Lässt die Simulation auf einem eigenen Hintergrund-Thread laufen (Trennung Physik / UI).
    /// Die Oberfläche gibt nur eine Zielzeit vor (Anzeigezeit + Vorlauf), der Thread rechnet bis dorthin voraus.
    /// Weil die Simulation der Anzeige immer etwas voraus ist, kann die UI den Zustand für jede
    /// Frame-Zeit aus der Telemetrie interpolieren. Das ergibt eine flüssige Bewegung, auch wenn der Thread
    /// in Schüben rechnet (Thread.Sleep hat unter Windows nur ~1–15 ms Auflösung).
    /// Alle Zugriffe auf die Simulation laufen über <see cref="Read{T}"/> bzw. <see cref="Write"/> (gemeinsames Lock).
    /// </summary>
    public sealed class SimulationRunner : IDisposable
    {
        private readonly object _lock = new();
        private readonly Thread _thread;
        private volatile bool _disposed;
        private CylinderSimulation _sim;
        private double _targetTime;

        /// <summary>Fehlermeldung, falls die Simulation abgebrochen ist (z. B. Notbremse im Solver).</summary>
        public string? Error { get; private set; }

        /// <summary>Gemessene Rechenzeit pro simulierter Sekunde [ms] (Diagnose).</summary>
        public double ComputeMsPerSimSecond { get; private set; }

        public SimulationRunner(CylinderSimulation sim)
        {
            _sim = sim;
            _thread = new Thread(Loop) { IsBackground = true, Name = "Simulation" };
            _thread.Start();
        }

        /// <summary>Bis zu dieser Simulationszeit soll vorausgerechnet werden.</summary>
        public double TargetTime
        {
            get { lock (_lock) return _targetTime; }
            set { lock (_lock) _targetTime = value; }
        }

        /// <summary>Ersetzt die Simulation (Reset).</summary>
        public void Replace(CylinderSimulation sim)
        {
            lock (_lock)
            {
                _sim = sim;
                _targetTime = 0.0;
                Error = null;
            }
        }

        public T Read<T>(Func<CylinderSimulation, T> reader)
        {
            lock (_lock) return reader(_sim);
        }

        public void Write(Action<CylinderSimulation> writer)
        {
            lock (_lock) writer(_sim);
        }

        private void Loop()
        {
            var sw = new Stopwatch();
            while (!_disposed)
            {
                bool worked = false;
                lock (_lock)
                {
                    if (Error == null && _sim.Time < _targetTime)
                    {
                        // In kleinen Paketen rechnen, damit die UI das Lock nie lange warten muss
                        int steps = Math.Min(50, (int)Math.Ceiling((_targetTime - _sim.Time) / _sim.SolverStep));
                        try
                        {
                            sw.Restart();
                            _sim.AdvanceSteps(steps);
                            double simSeconds = steps * _sim.SolverStep;
                            ComputeMsPerSimSecond = sw.Elapsed.TotalMilliseconds / simSeconds;
                        }
                        catch (InvalidOperationException ex)
                        {
                            Error = ex.Message;
                        }
                        worked = true;
                    }
                }
                if (!worked) Thread.Sleep(1);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _thread.Join(200);
        }
    }
}
