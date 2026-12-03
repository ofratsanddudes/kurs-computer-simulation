using System;
using System.Collections.Generic;

namespace TrussFemSolver.TrackA.Rendering
{
    /// <summary>
    /// Achsenteilung für die Diagramme: "schöne" Schrittweiten 1, 2, 2.5 oder 5 mal 10^n.
    /// Anders als Transform2D (isotrop, gleicher Maßstab in x und y für die Geometrie) haben die
    /// Diagramme zwei verschiedene Einheiten (m und mm), deshalb wird jede Achse für sich skaliert.
    /// </summary>
    public static class ChartScale
    {
        public static double NiceStep(double range, int targetTicks = 5)
        {
            if (range <= 0 || double.IsNaN(range)) return 1.0;
            double raw = range / Math.Max(targetTicks, 1);
            double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double norm = raw / mag;
            double nice = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 2.5 ? 2.5 : norm <= 5 ? 5 : 10;
            return nice * mag;
        }

        /// <summary>Obergrenze auf den nächsten Tick aufgerundet.</summary>
        public static double NiceMax(double max, int targetTicks = 5)
        {
            if (max <= 0) return 1.0;
            double step = NiceStep(max, targetTicks);
            return Math.Ceiling(max / step - 1e-9) * step;
        }

        /// <summary>Ticks von min bis max (inklusive) im Abstand step.</summary>
        public static List<double> Ticks(double min, double max, double step)
        {
            var ticks = new List<double>();
            if (step <= 0) return ticks;
            double first = Math.Ceiling(min / step - 1e-9) * step;
            for (double v = first; v <= max + step * 1e-6; v += step)
            {
                double r = Math.Round(v, 10);
                ticks.Add(r == 0.0 ? 0.0 : r); // -0 (aus Math.Ceiling(-1e-9)) würde als "-0" beschriftet
            }
            return ticks;
        }
    }
}
