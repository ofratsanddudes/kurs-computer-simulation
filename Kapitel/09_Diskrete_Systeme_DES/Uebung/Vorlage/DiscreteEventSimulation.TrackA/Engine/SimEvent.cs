using DiscreteEventSimulation.TrackA.Models;

namespace DiscreteEventSimulation.TrackA.Engine
{
    public enum EventKind
    {
        Arrival,    // neue Karosserie kommt am Puffer an
        Departure   // Kabine wird fertig, Karosserie verlässt die Lackierstraße
    }

    /// <summary>
    /// Ein Ereignis der Future Event List. Bei Departure sind Karosserie und Kabine gesetzt.
    /// </summary>
    public sealed record SimEvent(EventKind Kind, double Time, CarBody? Body = null, int Cabin = -1);
}
