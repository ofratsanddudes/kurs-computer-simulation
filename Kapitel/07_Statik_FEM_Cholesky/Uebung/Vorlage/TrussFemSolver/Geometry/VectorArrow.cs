using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TrussFemSolver.Geometry
{
    /// <summary>
    /// Kraftpfeile und Auflagersymbole auf dem Canvas.
    /// Übernommen aus Termin 03 (VectorTrussCanvas/Geometry/VectorArrow.cs) und erweitert:
    /// Pfeile können wahlweise mit der Spitze auf den Knoten zeigen (Lasten, Lagerreaktionen),
    /// die Beschriftung sitzt dann am Pfeilende.
    /// </summary>
    public static class VectorArrow
    {
        private const double TipLength = 14.0;
        private const double TipSpreadRad = 15.0 * Math.PI / 180.0;

        /// <summary>
        /// Zeichnet einen Kraftpfeil mit fester Pixellänge.
        /// </summary>
        /// <param name="anchor">Knoten auf dem Bildschirm</param>
        /// <param name="fx">Kraft Fx in Weltkoordinaten [kN]</param>
        /// <param name="fy">Kraft Fy in Weltkoordinaten [kN], positiv nach oben</param>
        /// <param name="pointsToAnchor">true: Spitze am Knoten (drückt auf den Knoten), false: Pfeil beginnt am Knoten</param>
        /// <param name="gapPx">Abstand der Spitze vom Knoten (z. B. Platz für das Lagersymbol)</param>
        public static void AddForceArrow(
            Canvas canvas,
            Point anchor,
            double fx,
            double fy,
            Brush color,
            double lengthPx = 65.0,
            bool pointsToAnchor = true,
            double gapPx = 0.0)
        {
            double norm = Math.Sqrt(fx * fx + fy * fy);
            if (norm < 1e-6) return;

            // Bildschirm-Y zeigt nach unten -> Fy-Komponente invertieren
            double ux = fx / norm;
            double uy = -fy / norm;

            Point tail, tip;
            if (pointsToAnchor)
            {
                tip = new Point(anchor.X - ux * gapPx, anchor.Y - uy * gapPx);
                tail = new Point(tip.X - ux * lengthPx, tip.Y - uy * lengthPx);
            }
            else
            {
                tail = new Point(anchor.X + ux * gapPx, anchor.Y + uy * gapPx);
                tip = new Point(tail.X + ux * lengthPx, tail.Y + uy * lengthPx);
            }

            canvas.Children.Add(new Line
            {
                X1 = tail.X, Y1 = tail.Y,
                X2 = tip.X - ux * TipLength * 0.8, Y2 = tip.Y - uy * TipLength * 0.8,
                Stroke = color,
                StrokeThickness = 2.5
            });

            double phi = Math.Atan2(uy, ux);
            var head = new Polygon
            {
                Points = new PointCollection
                {
                    tip,
                    new Point(tip.X - TipLength * Math.Cos(phi - TipSpreadRad), tip.Y - TipLength * Math.Sin(phi - TipSpreadRad)),
                    new Point(tip.X - TipLength * Math.Cos(phi + TipSpreadRad), tip.Y - TipLength * Math.Sin(phi + TipSpreadRad))
                },
                Fill = color,
                Stroke = color,
                StrokeThickness = 1.0
            };
            canvas.Children.Add(head);

            // Beschriftung am freien Pfeilende
            Point labelAnchor = pointsToAnchor ? tail : tip;
            double sign = pointsToAnchor ? -1.0 : 1.0;
            var label = new TextBlock
            {
                Text = $"{norm:F2} kN",
                Foreground = color,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, labelAnchor.X + sign * ux * 10 - label.DesiredSize.Width / 2.0);
            Canvas.SetTop(label, labelAnchor.Y + sign * uy * 10 - label.DesiredSize.Height / 2.0);
            canvas.Children.Add(label);
        }

        /// <summary>
        /// Zeichnet ein Auflagersymbol am Knoten.
        /// Festlager (X und Y fest): volles Dreieck mit Schraffur.
        /// Loselager (nur Y fest): offenes Dreieck mit Rollenspur (Doppellinie).
        /// Wandlager (nur X fest): liegendes Dreieck links vom Knoten mit Wandlinie.
        /// </summary>
        public static void AddSupport(Canvas canvas, Point p, bool fixX, bool fixY, double size = 16.0)
        {
            if (!fixX && !fixY) return;

            Brush stroke = Brushes.DimGray;
            double h = size;
            double b = size * 0.75;

            if (fixY)
            {
                // Dreieck unter dem Knoten, Spitze am Knoten
                canvas.Children.Add(new Polygon
                {
                    Points = new PointCollection { p, new Point(p.X - b, p.Y + h), new Point(p.X + b, p.Y + h) },
                    Fill = fixX ? Brushes.DimGray : Brushes.White,
                    Stroke = stroke,
                    StrokeThickness = 1.5
                });

                double yBase = p.Y + h + (fixX ? 2.0 : 5.0);
                AddLine(canvas, p.X - b - 6, yBase, p.X + b + 6, yBase, stroke, 1.5);

                if (fixX)
                {
                    // Schraffur des Festlagers
                    for (double x = p.X - b - 4; x <= p.X + b + 6; x += 5)
                    {
                        AddLine(canvas, x, yBase, x - 5, yBase + 6, stroke, 1.0);
                    }
                }
                else
                {
                    // Rollenspur des Loselagers
                    AddLine(canvas, p.X - b - 6, yBase + 4, p.X + b + 6, yBase + 4, stroke, 1.5);
                }
            }
            else
            {
                // Nur X fest: Wandlager, Dreieck liegt links vom Knoten
                canvas.Children.Add(new Polygon
                {
                    Points = new PointCollection { p, new Point(p.X - h, p.Y - b), new Point(p.X - h, p.Y + b) },
                    Fill = Brushes.White,
                    Stroke = stroke,
                    StrokeThickness = 1.5
                });

                double xWall = p.X - h - 5.0;
                AddLine(canvas, xWall + 4, p.Y - b - 6, xWall + 4, p.Y + b + 6, stroke, 1.5);
                AddLine(canvas, xWall, p.Y - b - 6, xWall, p.Y + b + 6, stroke, 1.5);
            }
        }

        private static void AddLine(Canvas canvas, double x1, double y1, double x2, double y2, Brush stroke, double thickness)
        {
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = stroke, StrokeThickness = thickness });
        }
    }
}
