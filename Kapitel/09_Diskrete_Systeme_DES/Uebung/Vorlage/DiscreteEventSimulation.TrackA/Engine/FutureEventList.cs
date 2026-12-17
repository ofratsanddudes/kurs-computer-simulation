namespace DiscreteEventSimulation.TrackA.Engine
{
    /// <summary>
    /// Future Event List (FEL) als min-Heap: .NET PriorityQueue mit dem Zeitstempel als Priorität.
    /// Enqueue und Dequeue in O(log n). Die Simulationsuhr springt immer auf die Zeit des
    /// obersten Elements (t ← t_event), es gibt keinen festen Zeitschritt.
    /// </summary>
    public sealed class FutureEventList
    {
        private readonly PriorityQueue<SimEvent, double> _queue = new();

        public int Count => _queue.Count;
        public bool IsEmpty => _queue.Count == 0;

        public void Schedule(SimEvent ev)
        {
            if (double.IsNaN(ev.Time)) throw new ArgumentException("Ereigniszeit ist NaN.", nameof(ev));
            _queue.Enqueue(ev, ev.Time);
        }

        public SimEvent Next() => _queue.Dequeue();

        public double PeekTime() => _queue.Peek().Time;
    }
}
