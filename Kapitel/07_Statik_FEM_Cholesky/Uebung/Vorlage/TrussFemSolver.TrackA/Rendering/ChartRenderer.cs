using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TrussFemSolver.TrackA.Analysis;

namespace TrussFemSolver.TrackA.Rendering
{
    /// <summary>Eine Kurve im Diagramm: Daten, Farbe, gestrichelt (= festgehaltene Momentaufnahme).</summary>
    public sealed record ChartSeries(LoadPathCurve Curve, Brush Color, bool Dashed);

    /// <summary>
    /// Liniendiagramm über der Laufkatzenposition, mit WPF-Shapes auf einem Canvas gezeichnet
    /// (kein zusätzliches NuGet-Paket, siehe Aufgabenblatt). Stil wie die T03-App.
    /// </summary>
    public static class ChartRenderer
    {
        private const double MarginLeft = 58, MarginRight = 18, MarginTop = 30, MarginBottom = 40;

        private static readonly Brush Axis = RenderStyles.Dimension;
        private static readonly Brush Grid = CreateFrozen(Color.FromArgb(50, 220, 220, 220));
        private static readonly Brush Label = CreateFrozen(Color.FromRgb(200, 200, 200));

        /// <param name="value">welcher Wert eines Punktes gezeichnet wird (Durchbiegung oder Ausnutzung)</param>
        /// <param name="limit">optionale Grenzlinie (z. B. eta = 1), null = keine</param>
        /// <param name="currentX">aktuelle Laufkatzenposition (Marker), null = kein Marker</param>
        public static void Render(
            Canvas canvas,
            string title,
            Func<CurvePoint, double> value,
            IReadOnlyList<ChartSeries> series,
            double xMin,
            double xMax,
            double? limit,
            string? limitLabel,
            double? currentX)
        {
            canvas.Children.Clear();
            double w = canvas.ActualWidth, h = canvas.ActualHeight;
            if (w < 120 || h < 90 || xMax <= xMin) return;

            // y-Bereich: 0 bis über den größten Wert aller Kurven (und die Grenzlinie)
            double yData = series.SelectMany(s => s.Curve.Points).Select(value).DefaultIfEmpty(0.0).Max();
            double yMax = ChartScale.NiceMax(Math.Max(yData * 1.08, (limit ?? 0.0) * 1.15));
            double yStep = ChartScale.NiceStep(yMax);
            double xStep = ChartScale.NiceStep(xMax - xMin, 8);

            double plotW = w - MarginLeft - MarginRight, plotH = h - MarginTop - MarginBottom;
            double X(double x) => MarginLeft + (x - xMin) / (xMax - xMin) * plotW;
            double Y(double y) => MarginTop + plotH - y / yMax * plotH;

            // Titel
            AddText(canvas, title, MarginLeft, 6, Brushes.White, 13, FontWeights.SemiBold);

            // Gitter + Achsbeschriftung
            foreach (double t in ChartScale.Ticks(0, yMax, yStep))
            {
                AddLine(canvas, X(xMin), Y(t), X(xMax), Y(t), Grid, 1);
                var lbl = AddText(canvas, Format(t), 0, 0, Label, 11);
                lbl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(lbl, MarginLeft - 8 - lbl.DesiredSize.Width);
                Canvas.SetTop(lbl, Y(t) - lbl.DesiredSize.Height / 2);
            }
            foreach (double t in ChartScale.Ticks(xMin, xMax, xStep))
            {
                AddLine(canvas, X(t), Y(0), X(t), Y(0) + 4, Axis, 1);
                var lbl = AddText(canvas, Format(t), 0, 0, Label, 11);
                lbl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(lbl, X(t) - lbl.DesiredSize.Width / 2);
                Canvas.SetTop(lbl, Y(0) + 6);
            }
            AddLine(canvas, X(xMin), Y(0), X(xMax), Y(0), Axis, 1.2);
            AddLine(canvas, X(xMin), Y(0), X(xMin), Y(yMax), Axis, 1.2);
            var xTitle = AddText(canvas, "Laufkatzenposition x [m]", 0, 0, Label, 11);
            xTitle.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(xTitle, MarginLeft + plotW / 2 - xTitle.DesiredSize.Width / 2);
            Canvas.SetTop(xTitle, h - 18);

            // Grenzlinie (z. B. Knicken bei eta = 1)
            if (limit is double lim && lim <= yMax)
            {
                canvas.Children.Add(new Line
                {
                    X1 = X(xMin), Y1 = Y(lim), X2 = X(xMax), Y2 = Y(lim),
                    Stroke = RenderStyles.Compression, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 6, 4 }
                });
                if (limitLabel != null)
                    AddText(canvas, limitLabel, X(xMin) + 6, Y(lim) - 17, RenderStyles.Compression, 11);
            }

            // Kurven (festgehaltene zuerst, die aktuelle oben drauf)
            foreach (var s in series.OrderByDescending(s => s.Dashed))
            {
                var pts = s.Curve.Points;
                if (pts.Count == 0) continue;

                var line = new Polyline
                {
                    Stroke = s.Color,
                    StrokeThickness = s.Dashed ? 1.5 : 2.2,
                    StrokeLineJoin = PenLineJoin.Round
                };
                if (s.Dashed) line.StrokeDashArray = new DoubleCollection { 5, 3 };
                foreach (var p in pts) line.Points.Add(new Point(X(p.X), Y(value(p))));
                canvas.Children.Add(line);
            }

            // Marker: aktuelle Laufkatzenposition auf der aktuellen Kurve
            var current = series.FirstOrDefault(s => !s.Dashed);
            if (currentX is double cx && current != null)
            {
                canvas.Children.Add(new Line
                {
                    X1 = X(cx), Y1 = Y(0), X2 = X(cx), Y2 = Y(yMax),
                    Stroke = RenderStyles.Trolley, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 }
                });
                var hit = current.Curve.Points.Where(p => Math.Abs(p.X - cx) < 1e-6).ToList();
                if (hit.Count > 0)
                {
                    double v = value(hit[0]);
                    var dot = new Ellipse { Width = 9, Height = 9, Fill = RenderStyles.Trolley, Stroke = Brushes.White, StrokeThickness = 1 };
                    Canvas.SetLeft(dot, X(cx) - 4.5);
                    Canvas.SetTop(dot, Y(v) - 4.5);
                    canvas.Children.Add(dot);
                    AddText(canvas, Format(v), X(cx) + 8, Y(v) - 18, RenderStyles.Trolley, 11, FontWeights.SemiBold);
                }
            }

            // Legende rechts oben
            double ly = 8;
            foreach (var s in series)
            {
                var lbl = AddText(canvas, s.Curve.Label, 0, 0, Label, 11);
                lbl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double lx = w - MarginRight - lbl.DesiredSize.Width;
                Canvas.SetLeft(lbl, lx);
                Canvas.SetTop(lbl, ly - 2);
                var sample = new Line { X1 = lx - 26, Y1 = ly + 6, X2 = lx - 6, Y2 = ly + 6, Stroke = s.Color, StrokeThickness = 2 };
                if (s.Dashed) sample.StrokeDashArray = new DoubleCollection { 3, 2 };
                canvas.Children.Add(sample);
                ly += 16;
            }
        }

        private static string Format(double v) => Math.Abs(v) < 1e-12 ? "0" : Math.Abs(v) >= 10 || v == Math.Round(v) ? v.ToString("0.#") : v.ToString("0.##");

        private static TextBlock AddText(Canvas canvas, string text, double x, double y, Brush color, double size, FontWeight? weight = null)
        {
            var tb = new TextBlock { Text = text, Foreground = color, FontSize = size, FontWeight = weight ?? FontWeights.Normal };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            canvas.Children.Add(tb);
            return tb;
        }

        private static void AddLine(Canvas canvas, double x1, double y1, double x2, double y2, Brush stroke, double thickness)
            => canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = stroke, StrokeThickness = thickness });

        private static SolidColorBrush CreateFrozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }
}
