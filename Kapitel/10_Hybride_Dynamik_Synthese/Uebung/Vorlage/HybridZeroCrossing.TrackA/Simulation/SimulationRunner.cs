namespace HybridZeroCrossing.TrackA.Simulation
{
    /// <summary>
    /// Lässt die Simulation auf einem eigenen Thread laufen (Trennung Physik / UI).
    /// Die Oberfläche gibt eine Zielzeit vor, der Thread rechnet bis dorthin voraus.
    /// Alle Zugriffe auf die Simulation laufen über <see cref="Read{T}"/> (gemeinsames Lock).
    /// </summary>
    public sealed class SimulationRunner : IDisposable
    {
        private readonly object _lock = new();
        private readonly Thread _thread;
        private volatile bool _disposed;
        private CylinderSimulation _sim;
        private double _targetTime;

        /// <summary>Fehlermeldung, falls die Simulation abgebrochen ist.</summary>
        public string? Error { get; private set; }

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
            while (!_disposed)
            {
                bool worked = false;
                lock (_lock)
                {
                    if (Error == null && _sim.Time < _targetTime)
                    {
                        // In kleinen Paketen rechnen, damit die UI nie lange auf das Lock warten muss
                        int steps = Math.Min(50, (int)Math.Ceiling((_targetTime - _sim.Time) / _sim.SolverStep));
                        try
                        {
                            _sim.AdvanceSteps(steps);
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
