namespace DiscreteEventSimulation.TrackA.Models
{
    /// <summary>
    /// Wartepuffer vor den Lackierkabinen mit Kapazität K und nicht-unterbrechender Priorität.
    /// Sortiert wird nach (Priorität, laufende Nummer): Express (0) vor Standard (1),
    /// innerhalb einer Klasse FIFO. PriorityQueue ist nicht stabil, deshalb die laufende Nummer.
    /// </summary>
    public sealed class PriorityBuffer
    {
        private readonly PriorityQueue<CarBody, (int Priority, long Sequence)> _queue = new();
        private long _sequence;

        public PriorityBuffer(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public int Capacity { get; }                    // K
        public int Count => _queue.Count;
        public int CountExpress { get; private set; }
        public int CountStandard => Count - CountExpress;
        public bool IsFull => Count >= Capacity;

        /// <summary>Reiht ein. Liefert false, wenn der Puffer voll ist (Karosserie wird abgewiesen).</summary>
        public bool TryEnqueue(CarBody body)
        {
            if (IsFull) return false;
            _queue.Enqueue(body, (body.Priority, _sequence++));
            if (body.Class == OrderClass.Express) CountExpress++;
            return true;
        }

        /// <summary>Nächste Karosserie für eine freie Kabine: zuerst Express, dann Standard.</summary>
        public CarBody Dequeue()
        {
            var body = _queue.Dequeue();
            if (body.Class == OrderClass.Express) CountExpress--;
            return body;
        }
    }
}
