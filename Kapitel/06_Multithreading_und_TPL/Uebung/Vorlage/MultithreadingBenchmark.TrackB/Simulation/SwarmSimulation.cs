using System.Diagnostics;

namespace MultithreadingBenchmark.TrackB.Simulation
{
    /// <summary>
    /// 2D-Schwarm-/Zombie-Horden-Simulation mit striktem Double-Buffering.
    ///
    /// Pro Zeitschritt:
    ///   1. Spatial Grid aus StateCurrent aufbauen (Counting Sort, seriell)
    ///   2. Parallel.For: Agent i liest nur aus StateCurrent und schreibt nur StateNext[i]
    ///   3. Referenztausch StateCurrent &lt;-&gt; StateNext
    ///
    /// Kräfte auf Agent i:
    ///   Zielverfolgung   a = k_att * e_r                (Einheitsvektor zum Ziel)
    ///   Wirbel           a = k_sw * R_sw/(R_sw + d) * e_t  (tangential)
    ///   Abstoßung        a = k_rep * (1 - d_ij/R) * e_ij   für d_ij &lt; R
    ///   Rauschen         a = U(-a_jit, +a_jit) je Achse  (Random.Shared)
    ///   Kopplung         v += 0,05 * (v_(i+1) mod N - v_i)
    ///   Dämpfung         v *= (1 - c * dt),  |v| &lt;= v_max(Typ)
    /// Integration: semi-implizites Euler (Euler-Cromer).
    /// </summary>
    public sealed class SwarmSimulation
    {
        public const double WorldSize = 1000.0;

        // --- Modellparameter -------------------------------------------------
        public double AttractionGain { get; set; } = 160.0;   // [m/s²]
        public double RunnerAttractionFactor { get; set; } = 1.8;
        public double SwirlGain { get; set; } = 120.0;        // [m/s²]
        public double SwirlRadius { get; set; } = 120.0;      // [m]
        public double RepulsionGain { get; set; } = 2500.0;   // [m/s²]
        public double Damping { get; set; } = 0.6;            // [1/s]
        public double VMaxWalker { get; set; } = 40.0;        // [m/s]
        public double VMaxRunner { get; set; } = 110.0;       // [m/s]
        public int MaxNeighbors { get; set; } = 24;           // Nachbarschaftsstichprobe (Kostenbremse)
        public double JitterAcceleration { get; set; } = 50.0; // Schwarm-Rauschen a_jitter [m/s²]
        public double CouplingFactor { get; set; } = 0.05;    // Kopplung an StateCurrent[(i + 1) % N]

        /// <summary>Abstoßungsradius = Zellgröße des Spatial Grid (fix nach Konstruktion).</summary>
        public double RepulsionRadius { get; }

        public IReadOnlyList<CircleObstacle> Obstacles { get; }

        // --- Double-Buffer ---------------------------------------------------
        private Agent[] _stateCurrent;
        private Agent[] _stateNext;

        /// <summary>Lesepuffer des aktuellen Zeitschritts.</summary>
        public Agent[] StateCurrent => _stateCurrent;

        /// <summary>Schreibpuffer (nach Step: der Zustand des vorherigen Schritts).</summary>
        public Agent[] StateNext => _stateNext;

        public int Count => _stateCurrent.Length;
        public long StepCount { get; private set; }

        private volatile TargetPoint _target = new(WorldSize / 2, WorldSize / 2);
        public TargetPoint Target => _target;

        // --- Spatial Grid (Counting Sort) -----------------------------------
        private readonly int _gridDim;
        private readonly int[] _cellStart;   // Länge Zellen+1, Agenten von Zelle c: [_cellStart[c], _cellStart[c+1])
        private readonly int[] _cellCursor;
        private readonly int[] _cellAgents;  // Agentenindizes, nach Zelle sortiert
        private readonly int[] _agentCell;

        // --- Telemetrie des letzten Schritts --------------------------------
        public double LastGridMs { get; private set; }
        public double LastForceMs { get; private set; }

        public static IReadOnlyList<CircleObstacle> DefaultObstacles { get; } = new[]
        {
            new CircleObstacle(280, 280, 60),
            new CircleObstacle(720, 310, 80),
            new CircleObstacle(310, 720, 70),
            new CircleObstacle(690, 700, 50)
        };

        public SwarmSimulation(int count, int seed = 42,
                               IReadOnlyList<CircleObstacle>? obstacles = null,
                               double runnerFraction = 0.2,
                               double repulsionRadius = 3.0)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (repulsionRadius <= 0) throw new ArgumentOutOfRangeException(nameof(repulsionRadius));

            RepulsionRadius = repulsionRadius;
            Obstacles = obstacles ?? DefaultObstacles;

            _stateCurrent = new Agent[count];
            _stateNext = new Agent[count];

            _gridDim = (int)Math.Ceiling(WorldSize / repulsionRadius);
            int cells = _gridDim * _gridDim;
            _cellStart = new int[cells + 1];
            _cellCursor = new int[cells];
            _cellAgents = new int[count];
            _agentCell = new int[count];

            Initialize(seed, runnerFraction);
        }

        /// <summary>Deterministische Startverteilung (gleicher Seed = gleicher Zustand).</summary>
        public void Initialize(int seed = 42, double runnerFraction = 0.2)
        {
            var rnd = new Random(seed);
            for (int i = 0; i < _stateCurrent.Length; i++)
            {
                double x, y;
                do
                {
                    x = rnd.NextDouble() * WorldSize;
                    y = rnd.NextDouble() * WorldSize;
                } while (IsInsideObstacle(x, y));

                var type = rnd.NextDouble() < runnerFraction ? AgentType.Runner : AgentType.Walker;
                _stateCurrent[i] = new Agent(x, y, rnd.NextDouble() * 10 - 5, rnd.NextDouble() * 10 - 5, type);
            }
            Array.Copy(_stateCurrent, _stateNext, _stateCurrent.Length);
            StepCount = 0;
        }

        /// <summary>Thread-sicher aus dem UI-Thread aufrufbar (atomarer Referenztausch).</summary>
        public void SetTarget(double x, double y)
        {
            _target = new TargetPoint(Math.Clamp(x, 0, WorldSize), Math.Clamp(y, 0, WorldSize));
        }

        public double MaxSpeed(AgentType type) => type == AgentType.Runner ? VMaxRunner : VMaxWalker;

        public bool IsInsideObstacle(double x, double y)
        {
            foreach (var o in Obstacles)
            {
                double dx = x - o.X, dy = y - o.Y;
                if (dx * dx + dy * dy < o.R * o.R) return true;
            }
            return false;
        }

        /// <summary>
        /// Ein Zeitschritt. threads &lt;= 1: klassische for-Schleife, sonst Parallel.For mit p Threads.
        /// Bei Abbruch wird nicht getauscht – StateCurrent bleibt ein konsistenter Zustand.
        /// </summary>
        public void Step(double dt, int threads, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            long t0 = Stopwatch.GetTimestamp();
            BuildGrid();                                  // serieller Anteil
            long t1 = Stopwatch.GetTimestamp();

            Agent[] current = _stateCurrent;
            Agent[] next = _stateNext;
            TargetPoint target = _target;                 // einmal pro Schritt lesen

            if (threads <= 1)
            {
                for (int i = 0; i < current.Length; i++)
                {
                    if ((i & 4095) == 0) cancellationToken.ThrowIfCancellationRequested();
                    UpdateAgent(i, current, next, target, dt);
                }
            }
            else
            {
                var options = new ParallelOptions
                {
                    MaxDegreeOfParallelism = threads,
                    CancellationToken = cancellationToken
                };
                Parallel.For(0, current.Length, options, i => UpdateAgent(i, current, next, target, dt));
            }
            long t2 = Stopwatch.GetTimestamp();

            // Referenztausch (Double-Buffering)
            _stateCurrent = next;
            _stateNext = current;
            StepCount++;

            LastGridMs = Stopwatch.GetElapsedTime(t0, t1).TotalMilliseconds;
            LastForceMs = Stopwatch.GetElapsedTime(t1, t2).TotalMilliseconds;
        }

        public void StepSequential(double dt, CancellationToken ct = default) => Step(dt, 1, ct);

        public void StepParallel(double dt, int threads, CancellationToken ct = default) => Step(dt, Math.Max(2, threads), ct);

        // --------------------------------------------------------------------

        private int CellCoord(double v)
        {
            int c = (int)(v / RepulsionRadius);
            return c < 0 ? 0 : (c >= _gridDim ? _gridDim - 1 : c);
        }

        /// <summary>Counting Sort der Agenten nach Gitterzelle (liest nur StateCurrent).</summary>
        internal void BuildGrid()
        {
            Agent[] s = _stateCurrent;
            int cells = _gridDim * _gridDim;
            Array.Clear(_cellStart);

            for (int i = 0; i < s.Length; i++)
            {
                int c = CellCoord(s[i].Y) * _gridDim + CellCoord(s[i].X);
                _agentCell[i] = c;
                _cellStart[c + 1]++;
            }
            for (int c = 0; c < cells; c++)
            {
                _cellStart[c + 1] += _cellStart[c];
            }
            Array.Copy(_cellStart, _cellCursor, cells);
            for (int i = 0; i < s.Length; i++)
            {
                _cellAgents[_cellCursor[_agentCell[i]]++] = i;
            }
        }

        internal ReadOnlySpan<int> GridAgents => _cellAgents;

        /// <summary>Liest ausschließlich aus current, schreibt ausschließlich next[i].</summary>
        private void UpdateAgent(int i, Agent[] current, Agent[] next, TargetPoint target, double dt)
        {
            Agent a = current[i];
            double ax = 0.0, ay = 0.0;

            // 1) Zielverfolgung + Wirbel
            double dx = target.X - a.X;
            double dy = target.Y - a.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy) + 1e-9;
            double ux = dx / dist, uy = dy / dist;

            double att = a.Type == AgentType.Runner ? AttractionGain * RunnerAttractionFactor : AttractionGain;
            double swirl = SwirlGain * SwirlRadius / (SwirlRadius + dist);
            ax += att * ux - swirl * uy;
            ay += att * uy + swirl * ux;

            // 2) Abstoßung lokaler Nachbarn: eigene Zelle zuerst, dann die 8 Nachbarzellen im Ring.
            //    Der Startpunkt im Ring rotiert mit i, sonst würde die gedeckelte Stichprobe
            //    immer dieselbe Seite bevorzugen und den Schwarm systematisch verschieben.
            double r = RepulsionRadius, r2 = r * r;
            int cx = CellCoord(a.X), cy = CellCoord(a.Y);
            int examined = 0;
            int ringStart = i & 7;
            for (int n = 0; n < 9 && examined < MaxNeighbors; n++)
            {
                int ox = 0, oy = 0;
                if (n > 0)
                {
                    int ring = (ringStart + n - 1) & 7;
                    ox = RingDx[ring];
                    oy = RingDy[ring];
                }
                int gx = cx + ox, gy = cy + oy;
                if ((uint)gx >= (uint)_gridDim || (uint)gy >= (uint)_gridDim) continue;

                int c = gy * _gridDim + gx;
                for (int k = _cellStart[c]; k < _cellStart[c + 1] && examined < MaxNeighbors; k++)
                {
                    int j = _cellAgents[k];
                    if (j == i) continue;
                    examined++;

                    double rx = a.X - current[j].X;
                    double ry = a.Y - current[j].Y;
                    double d2 = rx * rx + ry * ry;
                    if (d2 < r2 && d2 > 1e-12)
                    {
                        double d = Math.Sqrt(d2);
                        double f = RepulsionGain * (1.0 - d / r) / d;
                        ax += f * rx;
                        ay += f * ry;
                    }
                }
            }

            // 3) Stochastisches Schwarm-Rauschen in [-a_jitter, +a_jitter].
            //    Random.Shared ist thread-sicher (eigener Generator je Thread, kein Lock).
            if (JitterAcceleration > 0.0)
            {
                ax += (2.0 * Random.Shared.NextDouble() - 1.0) * JitterAcceleration;
                ay += (2.0 * Random.Shared.NextDouble() - 1.0) * JitterAcceleration;
            }

            // 4) Schwarm-Kopplung: 5 % Angleichung an die Geschwindigkeit des zyklischen Nachbarn (nur lesen aus current)
            Agent nb = current[(i + 1) % current.Length];
            double vx0 = a.Vx + CouplingFactor * (nb.Vx - a.Vx);
            double vy0 = a.Vy + CouplingFactor * (nb.Vy - a.Vy);

            // 5) Integration (Euler-Cromer) + Dämpfung + Geschwindigkeitsbegrenzung
            double damp = Math.Max(0.0, 1.0 - Damping * dt);
            double vx = (vx0 + dt * ax) * damp;
            double vy = (vy0 + dt * ay) * damp;

            double vmax = MaxSpeed(a.Type);
            double v2 = vx * vx + vy * vy;
            if (v2 > vmax * vmax)
            {
                double scale = vmax / Math.Sqrt(v2);
                vx *= scale;
                vy *= scale;
            }

            double x = a.X + dt * vx;
            double y = a.Y + dt * vy;

            // 6) Ränder: Reflexion
            if (x < 0) { x = -x; vx = -vx; }
            else if (x > WorldSize) { x = 2 * WorldSize - x; vx = -vx; }
            if (y < 0) { y = -y; vy = -vy; }
            else if (y > WorldSize) { y = 2 * WorldSize - y; vy = -vy; }
            x = Math.Clamp(x, 0, WorldSize);
            y = Math.Clamp(y, 0, WorldSize);

            // 7) Kreishindernisse: auf Oberfläche zurückschieben, Normalkomponente spiegeln
            foreach (var o in Obstacles)
            {
                double px = x - o.X, py = y - o.Y;
                double pd2 = px * px + py * py;
                if (pd2 < o.R * o.R)
                {
                    double pd = Math.Sqrt(pd2);
                    double nx = pd > 1e-9 ? px / pd : 1.0;
                    double ny = pd > 1e-9 ? py / pd : 0.0;
                    x = o.X + nx * o.R;
                    y = o.Y + ny * o.R;
                    double vn = vx * nx + vy * ny;
                    if (vn < 0)
                    {
                        vx -= 2 * vn * nx;
                        vy -= 2 * vn * ny;
                    }
                }
            }

            next[i] = new Agent(x, y, vx, vy, a.Type);
        }

        // 8 Nachbarzellen im Uhrzeigersinn
        private static readonly int[] RingDx = { 1, 1, 0, -1, -1, -1, 0, 1 };
        private static readonly int[] RingDy = { 0, 1, 1, 1, 0, -1, -1, -1 };

        // --------------------------------------------------------------------

        /// <summary>Zeichnet StateCurrent in einen BGRA32-Puffer. Nur vom Thread aufrufen, der Step ausführt.</summary>
        public void RenderToPixelBuffer(uint[] buffer, int width, int height)
        {
            Array.Fill(buffer, 0xFF0E1117u);
            double sx = (width - 1) / WorldSize, sy = (height - 1) / WorldSize;

            // Hindernisse
            foreach (var o in Obstacles)
            {
                int x0 = Math.Max(0, (int)((o.X - o.R) * sx)), x1 = Math.Min(width - 1, (int)((o.X + o.R) * sx));
                int y0 = Math.Max(0, (int)((o.Y - o.R) * sy)), y1 = Math.Min(height - 1, (int)((o.Y + o.R) * sy));
                double rPix2 = o.R * sx * o.R * sy;
                for (int py = y0; py <= y1; py++)
                {
                    for (int px = x0; px <= x1; px++)
                    {
                        double ddx = px - o.X * sx, ddy = py - o.Y * sy;
                        if (ddx * ddx + ddy * ddy <= rPix2) buffer[py * width + px] = 0xFF37474Fu;
                    }
                }
            }

            // Agenten
            Agent[] s = _stateCurrent;
            for (int i = 0; i < s.Length; i++)
            {
                int px = (int)(s[i].X * sx), py = (int)(s[i].Y * sy);
                if ((uint)px < (uint)width && (uint)py < (uint)height)
                {
                    buffer[py * width + px] = s[i].Type == AgentType.Runner ? 0xFFFF7043u : 0xFF9CCC65u;
                }
            }

            // Zielpunkt als Fadenkreuz
            var t = _target;
            int tx = (int)Math.Clamp(t.X * sx, 5, width - 6), ty = (int)Math.Clamp(t.Y * sy, 5, height - 6);
            for (int d = -5; d <= 5; d++)
            {
                buffer[ty * width + tx + d] = 0xFFFFFFFFu;
                buffer[(ty + d) * width + tx] = 0xFFFFFFFFu;
            }
        }
    }
}
