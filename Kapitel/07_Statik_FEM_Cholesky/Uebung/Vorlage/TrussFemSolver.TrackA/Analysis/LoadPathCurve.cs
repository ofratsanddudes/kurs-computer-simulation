using System;
using System.Collections.Generic;
using System.Linq;

namespace TrussFemSolver.TrackA.Analysis
{
    /// <summary>Ein Punkt der Kurve über der Laufkatzenposition.</summary>
    public readonly record struct CurvePoint(double X, double DeflectionMm, double Utilization);

    /// <summary>
    /// Ergebnis über der Laufkatzenposition (Einflusslinie der größten Durchbiegung und der Knickausnutzung)
    /// für eine Laststufe. Wird bei jeder Laststellung ergänzt; dieselbe Position ersetzt den alten Wert,
    /// damit auch Hin- und Herschieben am Slider eine saubere Kurve über x ergibt.
    /// </summary>
    public sealed class LoadPathCurve
    {
        private readonly SortedDictionary<double, CurvePoint> _points = new();

        public string Label { get; set; }

        public LoadPathCurve(string label) => Label = label;

        public int Count => _points.Count;

        /// <summary>Punkte nach x sortiert.</summary>
        public IReadOnlyList<CurvePoint> Points => _points.Values.ToList();

        public void Add(double x, double deflectionMm, double utilization)
        {
            double key = Math.Round(x, 6);
            _points[key] = new CurvePoint(key, deflectionMm, utilization);
        }

        public void Add(CraneState state)
            => Add(state.Position, -state.MinDeflectionY * 1000.0, state.Critical?.Utilization ?? 0.0);

        public void Clear() => _points.Clear();

        /// <summary>Kopie mit neuem Namen (Momentaufnahme zum Vergleichen).</summary>
        public LoadPathCurve Snapshot(string label)
        {
            var copy = new LoadPathCurve(label);
            foreach (var p in _points.Values) copy._points[p.X] = p;
            return copy;
        }
    }
}
