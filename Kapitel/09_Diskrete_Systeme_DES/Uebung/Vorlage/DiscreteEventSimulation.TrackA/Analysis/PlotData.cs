namespace DiscreteEventSimulation.TrackA.Analysis
{
    /// <summary>Hilfsfunktionen, die Rohdaten in plotfertige Arrays umwandeln (ohne ScottPlot-Abhängigkeit).</summary>
    public static class PlotData
    {
        /// <summary>
        /// Relative Häufigkeit in % je Klasse [i·w, (i+1)·w). Werte ≥ maxValue landen in der letzten Klasse,
        /// damit die Summe 100 % bleibt.
        /// </summary>
        public static (double[] Centers, double[] Percent) Histogram(IReadOnlyList<double> values, double maxValue, int bins)
        {
            if (bins < 1 || maxValue <= 0) throw new ArgumentOutOfRangeException();
            double width = maxValue / bins;
            var centers = new double[bins];
            var percent = new double[bins];
            for (int i = 0; i < bins; i++) centers[i] = (i + 0.5) * width;
            if (values.Count == 0) return (centers, percent);

            foreach (double v in values)
            {
                int i = (int)(v / width);
                percent[Math.Clamp(i, 0, bins - 1)]++;
            }
            for (int i = 0; i < bins; i++) percent[i] *= 100.0 / values.Count;
            return (centers, percent);
        }

        /// <summary>p-Quantil (0..1) über Sortieren, für die Skalierung der Histogramm-Achse.</summary>
        public static double Quantile(IEnumerable<double> values, double p)
        {
            var sorted = values.OrderBy(v => v).ToArray();
            if (sorted.Length == 0) return 0.0;
            int idx = (int)Math.Clamp(Math.Ceiling(p * sorted.Length) - 1, 0, sorted.Length - 1);
            return sorted[idx];
        }

        /// <summary>
        /// Treppenkurve für einen stückweise konstanten Verlauf: Wert y_i gilt von t_i bis t_(i+1).
        /// Liefert die Punkte (t_0,y_0), (t_1,y_0), (t_1,y_1), (t_2,y_1), …
        /// </summary>
        public static (double[] X, double[] Y) Steps(IReadOnlyList<double> times, IReadOnlyList<double> values, double tEnd)
        {
            int n = times.Count;
            var x = new List<double>(2 * n + 2) { 0.0 };
            var y = new List<double>(2 * n + 2) { 0.0 };   // System startet leer
            for (int i = 0; i < n; i++)
            {
                x.Add(times[i]); y.Add(y[^1]);          // waagrecht bis zum Ereignis
                x.Add(times[i]); y.Add(values[i]);      // senkrechter Sprung
            }
            x.Add(tEnd); y.Add(y[^1]);
            return (x.ToArray(), y.ToArray());
        }
    }
}
