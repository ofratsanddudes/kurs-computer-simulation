using DiscreteEventSimulation.TrackA.Engine;
using DiscreteEventSimulation.TrackA.Models;

namespace DiscreteEventSimulation.TrackA.Simulation
{
    /// <summary>
    /// Lackierstraße als M/M/c/K-System mit nicht-unterbrechender Priorität (Track A).
    /// Ereignisgesteuert: Die Uhr springt von Ereignis zu Ereignis (t ← t_event), dazwischen
    /// bleibt der Zustand konstant. Daher sind die Zeitintegrale ∫L(t)dt exakte Rechteckflächen.
    /// </summary>
    public static class PaintShopSimulation
    {
        public static PaintShopResult Run(PaintShopConfig cfg, int seed)
        {
            cfg.Validate();

            // Getrennte Zufallsströme für Ankünfte, Auftragsklasse und Bedienzeit.
            // Jeder Lauf hat eigene Instanzen -> keine geteilten Objekte zwischen Threads.
            var rndArrival = new System.Random(seed);
            var rndClass = new System.Random(unchecked(seed + 1_000_003));
            var rndService = new System.Random(unchecked(seed + 2_000_003));

            int c = cfg.Cabins;
            double tEnd = cfg.Duration;
            double tWarm = cfg.WarmUp;

            var fel = new FutureEventList();
            var buffer = new PriorityBuffer(cfg.BufferCapacity);
            var cabin = new CarBody?[c];           // null = frei
            var busyByClass = new int[2];          // belegte Kabinen je Klasse
            int busy = 0;

            // Zähler und Summen (nur Karosserien, die nach der Aufwärmphase ankommen)
            var arrived = new long[2];
            var rejected = new long[2];
            var served = new long[2];
            var sumW = new double[2];
            var sumWq = new double[2];
            var maxWq = new double[2];

            // Zeitintegrale ∫ L_q,k(t) dt und ∫ L_k(t) dt über [T_warm, T_max]
            var areaQueue = new double[2];
            var areaSystem = new double[2];
            var cabinBusyTime = new double[c];

            var bodies = new List<CarBody>(cfg.KeepBodies ? (int)Math.Min(int.MaxValue / 2, cfg.ArrivalRate * (tEnd - tWarm) * 1.05) : 0);
            var trace = new List<TracePoint>();
            int maxQueue = 0;
            long events = 0;
            long nextId = 0;

            double lastTime = 0.0;

            // Integriert den (konstanten) Zustand über [lastTime, t], aber nur den Teil nach T_warm
            void Accumulate(double t)
            {
                double from = Math.Max(lastTime, tWarm);
                double dt = t - from;
                if (dt > 0)
                {
                    int qE = buffer.CountExpress, qS = buffer.CountStandard;
                    areaQueue[0] += qE * dt;
                    areaQueue[1] += qS * dt;
                    areaSystem[0] += (qE + busyByClass[0]) * dt;
                    areaSystem[1] += (qS + busyByClass[1]) * dt;
                    for (int i = 0; i < c; i++)
                        if (cabin[i] != null) cabinBusyTime[i] += dt;
                }
                lastTime = t;
            }

            // Karosserie in Kabine i einlegen und Departure einplanen
            void StartService(CarBody body, int i, double t)
            {
                body.Cabin = i;
                body.ServiceStartTime = t;
                body.ServiceDuration = ExponentialSampler.Sample(rndService, cfg.ServiceRate);
                cabin[i] = body;
                busy++;
                busyByClass[(int)body.Class]++;
                fel.Schedule(new SimEvent(EventKind.Departure, t + body.ServiceDuration, body, i));
            }

            fel.Schedule(new SimEvent(EventKind.Arrival, ExponentialSampler.Sample(rndArrival, cfg.ArrivalRate)));

            while (!fel.IsEmpty && fel.PeekTime() <= tEnd)
            {
                var ev = fel.Next();
                double t = ev.Time;          // Zeitsprung auf das nächste Ereignis
                Accumulate(t);
                events++;

                if (ev.Kind == EventKind.Arrival)
                {
                    // Folgeankunft sofort einplanen (Poisson-Prozess)
                    fel.Schedule(new SimEvent(EventKind.Arrival, t + ExponentialSampler.Sample(rndArrival, cfg.ArrivalRate)));

                    var cls = rndClass.NextDouble() < cfg.ExpressShare ? OrderClass.Express : OrderClass.Standard;
                    var body = new CarBody(++nextId, cls, t);
                    bool counted = t >= tWarm;
                    if (counted) arrived[(int)cls]++;

                    int free = Array.IndexOf(cabin, null);
                    if (free >= 0)
                    {
                        StartService(body, free, t);                       // Kabine frei -> sofort lackieren
                    }
                    else if (!buffer.TryEnqueue(body))
                    {
                        if (counted) rejected[(int)cls]++;                 // Puffer voll -> Notfallspur
                    }
                    else
                    {
                        maxQueue = Math.Max(maxQueue, buffer.Count);
                    }
                }
                else // Departure
                {
                    var body = ev.Body!;
                    int i = ev.Cabin;
                    body.DepartureTime = t;
                    cabin[i] = null;
                    busy--;
                    busyByClass[(int)body.Class]--;

                    if (body.ArrivalTime >= tWarm)
                    {
                        int k = (int)body.Class;
                        served[k]++;
                        sumW[k] += body.SystemTime;
                        sumWq[k] += body.WaitTime;
                        maxWq[k] = Math.Max(maxWq[k], body.WaitTime);
                        if (cfg.KeepBodies) bodies.Add(body);
                    }

                    // Nicht-unterbrechend: Die Kabine nimmt erst jetzt (nach Fertigstellung) den nächsten
                    // Auftrag aus dem Puffer, und zwar den mit der höchsten Priorität.
                    if (buffer.Count > 0)
                        StartService(buffer.Dequeue(), i, t);
                }

                if (t <= cfg.TraceUntil)
                    trace.Add(new TracePoint(t, buffer.Count, busy));
            }

            Accumulate(tEnd);   // letztes Intervall bis T_max

            double T = tEnd - tWarm;
            ClassStatistics Stats(int k) => new()
            {
                Arrived = arrived[k],
                Rejected = rejected[k],
                Served = served[k],
                EffectiveArrivalRate = served[k] / T,
                MeanSystemTime = served[k] > 0 ? sumW[k] / served[k] : 0.0,
                MeanWaitTime = served[k] > 0 ? sumWq[k] / served[k] : 0.0,
                MaxWaitTime = maxWq[k],
                MeanInSystem = areaSystem[k] / T,
                MeanInQueue = areaQueue[k] / T
            };

            long servedTotal = served[0] + served[1];
            var total = new ClassStatistics
            {
                Arrived = arrived[0] + arrived[1],
                Rejected = rejected[0] + rejected[1],
                Served = servedTotal,
                EffectiveArrivalRate = servedTotal / T,
                MeanSystemTime = servedTotal > 0 ? (sumW[0] + sumW[1]) / servedTotal : 0.0,
                MeanWaitTime = servedTotal > 0 ? (sumWq[0] + sumWq[1]) / servedTotal : 0.0,
                MaxWaitTime = Math.Max(maxWq[0], maxWq[1]),
                MeanInSystem = (areaSystem[0] + areaSystem[1]) / T,
                MeanInQueue = (areaQueue[0] + areaQueue[1]) / T
            };

            return new PaintShopResult
            {
                Config = cfg,
                Seed = seed,
                Total = total,
                Express = Stats(0),
                Standard = Stats(1),
                CabinUtilization = cabinBusyTime.Select(b => b / T).ToArray(),
                MaxQueueObserved = maxQueue,
                EventsProcessed = events,
                Bodies = bodies,
                Trace = trace
            };
        }
    }
}
