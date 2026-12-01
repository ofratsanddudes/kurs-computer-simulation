namespace MultithreadingBenchmark.TrackB.Simulation
{
    /// <summary>Agententyp: langsame „Walker“-Zombies und schnelle „Runner“.</summary>
    public enum AgentType : byte
    {
        Walker = 0,
        Runner = 1
    }

    /// <summary>
    /// Zustand eines Agenten (Werttyp für Cache-Lokalität im Array).
    /// </summary>
    public struct Agent
    {
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public AgentType Type;

        public Agent(double x, double y, double vx, double vy, AgentType type)
        {
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
            Type = type;
        }
    }

    /// <summary>Kreisförmiges Hindernis auf der Karte.</summary>
    public readonly record struct CircleObstacle(double X, double Y, double R);

    /// <summary>
    /// Zielpunkt als unveränderliches Objekt: Der UI-Thread tauscht nur die Referenz
    /// (atomar), der Worker liest sie einmal pro Zeitschritt – kein „halbes“ Update von X/Y.
    /// </summary>
    public sealed record TargetPoint(double X, double Y);
}
