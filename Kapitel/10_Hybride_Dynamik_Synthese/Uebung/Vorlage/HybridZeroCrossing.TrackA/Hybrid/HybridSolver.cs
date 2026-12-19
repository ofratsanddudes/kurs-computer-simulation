namespace HybridZeroCrossing.TrackA.Hybrid
{
    /// <summary>
    /// Hybrider Integrator: RK4-Flussphasen + Zero-Crossing-Bisektion auf alpha in [0, 1] mit Zeitschritt-Teilung
    ///   alpha* · h  ->  Event (Reset)  ->  (1 - alpha*) · h
    /// Bei mehreren Zero-Crossings im selben Schritt wird das zeitlich erste behandelt, danach geht es mit dem
    /// Restschritt weiter (der auch weitere Events enthalten darf).
    /// </summary>
    public sealed class HybridSolver
    {
        /// <summary>Auf der Schaltfläche gilt |z| &lt;= ContactEpsilon (nach einem Reset ist z exakt 0).</summary>
        public double ContactEpsilon { get; set; } = 1e-9;

        /// <summary>Notbremse gegen Endlosschleifen. Wird bei funktionierendem Zeno-Schutz nie erreicht.</summary>
        public int MaxEventsPerStep { get; set; } = 50;

        public int BisectionCalls { get; private set; }
        public int BisectionIterations { get; private set; }
        public int MaxEventsInOneStep { get; private set; }

        /// <summary>
        /// Integriert das hybride Modell von t über h. Events werden an <paramref name="eventLog"/> angehängt.
        /// </summary>
        public double[] Step(IHybridModel model, double t, double[] x, double h, List<HybridEvent> eventLog)
        {
            double tCur = t;
            double remaining = h;
            double[] xCur = (double[])x.Clone();
            int eventsThisStep = 0;

            while (remaining > 1e-12)
            {
                double[] z0 = model.Indicators(xCur);
                double[] xTrial = Rk4(model, tCur, xCur, remaining);
                double[] z1 = model.Indicators(xTrial);

                // 1. Echte Vorzeichenwechsel z0 > 0, z1 <= 0 suchen -> frühestes Event per Bisektion
                int first = -1;
                double alphaFirst = double.MaxValue;
                for (int i = 0; i < z0.Length; i++)
                {
                    if (z0[i] > ContactEpsilon && z1[i] <= 0.0)
                    {
                        int index = i;
                        double[] xStart = xCur;
                        double tStart = tCur;
                        double h0 = remaining;
                        double alpha = Bisection.FindRoot(
                            a => model.Indicators(Rk4(model, tStart, xStart, a * h0))[index],
                            z0[i], out int iterations);

                        BisectionCalls++;
                        BisectionIterations += iterations;

                        if (alpha < alphaFirst)
                        {
                            alphaFirst = alpha;
                            first = i;
                        }
                    }
                }

                // 2. Start genau auf der Schaltfläche, Ende dahinter -> kein Vorzeichenwechsel vorhanden
                int boundary = -1;
                if (first < 0)
                {
                    for (int i = 0; i < z0.Length; i++)
                    {
                        if (z0[i] <= ContactEpsilon && z1[i] < 0.0)
                        {
                            boundary = i;
                            break;
                        }
                    }
                }

                if (first < 0 && boundary < 0)
                {
                    // Kein Event: Schritt annehmen
                    xCur = xTrial;
                    tCur += remaining;
                    remaining = 0.0;
                    break;
                }

                if (++eventsThisStep > MaxEventsPerStep)
                {
                    throw new InvalidOperationException(
                        $"Mehr als {MaxEventsPerStep} Events in einem Schritt bei t = {tCur:F6} s (Zeno-Schutz greift nicht).");
                }

                if (first >= 0)
                {
                    // 3. Teil-Integration bis t* = t + alpha* · h, dann diskreter Reset
                    double dt1 = alphaFirst * remaining;
                    xCur = Rk4(model, tCur, xCur, dt1);
                    tCur += dt1;
                    remaining -= dt1;
                    double residual = Math.Abs(model.Indicators(xCur)[first]);
                    eventLog.Add(model.HandleEvent(first, tCur, xCur, residual));
                }
                else
                {
                    eventLog.Add(model.HandleBoundaryStart(boundary, tCur, xCur));
                }
                // 4. Schleife integriert den Restschritt (1 - alpha*) · h im neuen Modus weiter
            }

            MaxEventsInOneStep = Math.Max(MaxEventsInOneStep, eventsThisStep);
            return xCur;
        }

        /// <summary>Klassisches Runge-Kutta 4. Ordnung für die Flussphase (ein Teilschritt).</summary>
        public static double[] Rk4(IHybridModel model, double t, double[] x, double h)
        {
            int n = x.Length;
            if (h <= 0.0) return (double[])x.Clone();

            double[] k1 = model.Derivatives(t, x);
            double[] tmp = new double[n];
            for (int i = 0; i < n; i++) tmp[i] = x[i] + 0.5 * h * k1[i];
            double[] k2 = model.Derivatives(t + 0.5 * h, tmp);
            for (int i = 0; i < n; i++) tmp[i] = x[i] + 0.5 * h * k2[i];
            double[] k3 = model.Derivatives(t + 0.5 * h, tmp);
            for (int i = 0; i < n; i++) tmp[i] = x[i] + h * k3[i];
            double[] k4 = model.Derivatives(t + h, tmp);

            double[] next = new double[n];
            for (int i = 0; i < n; i++)
            {
                next[i] = x[i] + h / 6.0 * (k1[i] + 2.0 * k2[i] + 2.0 * k3[i] + k4[i]);
            }
            return next;
        }
    }
}
