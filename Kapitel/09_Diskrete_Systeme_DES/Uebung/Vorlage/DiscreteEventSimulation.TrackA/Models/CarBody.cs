namespace DiscreteEventSimulation.TrackA.Models
{
    public enum OrderClass
    {
        Express = 0,   // Priorität 0 (höchster Vorrang)
        Standard = 1   // Priorität 1
    }

    /// <summary>
    /// Eine Karosserie mit allen Zeitstempeln. W = t_out − t_in, W_q = t_start − t_in.
    /// </summary>
    public sealed class CarBody
    {
        public CarBody(long id, OrderClass orderClass, double arrivalTime)
        {
            Id = id;
            Class = orderClass;
            ArrivalTime = arrivalTime;
        }

        public long Id { get; }
        public OrderClass Class { get; }
        public int Priority => (int)Class;

        public double ArrivalTime { get; }                  // t_in
        public double ServiceStartTime { get; set; } = double.NaN;
        public double ServiceDuration { get; set; } = double.NaN;
        public double DepartureTime { get; set; } = double.NaN;   // t_out
        public int Cabin { get; set; } = -1;

        public double WaitTime => ServiceStartTime - ArrivalTime;    // W_q
        public double SystemTime => DepartureTime - ArrivalTime;     // W
    }
}
