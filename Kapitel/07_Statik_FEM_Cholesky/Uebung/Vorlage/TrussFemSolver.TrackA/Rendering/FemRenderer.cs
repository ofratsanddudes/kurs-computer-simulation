using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TrussFemSolver.TrackA.Analysis;
using TrussFemSolver.TrackA.Fem;
using TrussFemSolver.TrackA.Geometry;

namespace TrussFemSolver.TrackA.Rendering
{
    /// <summary>
    /// Zeichnet das FEM-Ergebnis auf den Canvas. Baut auf meiner T03-Darstellung auf:
    /// Transform2D (Auto-Fit, Zoom, Pan), VectorArrow (Kraftpfeile), RenderStyles (eingefrorene Brushes)
    /// und TrussRenderer.DrawDimensionChains (DIN-406-Bemaßung).
    /// </summary>
    public static class FemRenderer
    {
        private const double ReactionArrowPx = 55.0;
        private const double LoadArrowPx = 60.0;

        public static void Render(
            Canvas canvas,
            PortalCrane crane,
            CraneState state,
            Transform2D t,
            double deformScale,
            bool showForceLabels,
            bool blinkOn)
        {
            canvas.Children.Clear();

            var model = crane.Model;
            var sol = state.Solution;
            var u = sol.Displacements;

            Point Undeformed(Node n) => t.WorldToScreen(n.X, n.Y);
            Point Deformed(Node n) => t.WorldToScreen(n.X + u[n.DofX] * deformScale, n.Y + u[n.DofY] * deformScale);

            // 1. DIN-406-Bemaßung des Trägers (aus T03), unterhalb des tiefsten verformten Knotens
            if (crane.Geometry != null)
            {
                double deformedBottom = model.Nodes.Max(n => Deformed(n).Y) + 12.0;
                TrussRenderer.DrawDimensionChains(canvas, crane.Geometry, t, deformedBottom);
            }

            // 2. Unverformtes System gestrichelt
            foreach (var e in model.Elements)
            {
                var a = Undeformed(e.Node1);
                var b = Undeformed(e.Node2);
                canvas.Children.Add(new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = RenderStyles.Undeformed,
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 4, 3 }
                });
            }

            // 3. Verformtes System: Farbe nach Vorzeichen, Linienstärke w = 2 + 3 |N| / N_max
            double nMax = Math.Max(state.MaxAbsForce, 1e-9);
            foreach (var e in model.Elements)
            {
                var a = Deformed(e.Node1);
                var b = Deformed(e.Node2);
                double force = sol.ElementForces[e.Id];
                var buckling = state.Buckling[e.Id];
                double w = 2.0 + 3.0 * Math.Abs(force) / nMax;

                Brush color;
                if (buckling.IsBuckling)
                {
                    color = blinkOn ? RenderStyles.BucklingA : RenderStyles.BucklingB;
                    w = Math.Max(w, 5.0);
                }
                else if (Math.Abs(force) < 1.0) color = RenderStyles.ZeroForce;
                else color = force > 0.0 ? RenderStyles.Tension : RenderStyles.Compression;

                canvas.Children.Add(new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = color,
                    StrokeThickness = w,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });

                if (showForceLabels && Math.Abs(force) >= 1.0)
                {
                    var label = new TextBlock
                    {
                        Text = $"{force / 1000.0:F1}",
                        Foreground = color,
                        Background = RenderStyles.ForceLabelBackground,
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold
                    };
                    label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    Canvas.SetLeft(label, (a.X + b.X) / 2.0 - label.DesiredSize.Width / 2.0);
                    Canvas.SetTop(label, (a.Y + b.Y) / 2.0 - label.DesiredSize.Height / 2.0);
                    canvas.Children.Add(label);
                }
            }

            // 4. Auflager (Richtung aus den gesperrten DOFs) und Lagerreaktionen
            foreach (var n in model.Nodes)
            {
                bool fixX = model.FixedDofs.Contains(n.DofX);
                bool fixY = model.FixedDofs.Contains(n.DofY);
                if (!fixX && !fixY) continue;

                var p = Deformed(n);
                DrawSupport(canvas, p, fixX, fixY);

                double rx = sol.ReactionForces.GetValueOrDefault(n.DofX, 0.0) / 1000.0;
                double ry = sol.ReactionForces.GetValueOrDefault(n.DofY, 0.0) / 1000.0;
                if (Math.Abs(rx) < 1e-6) rx = 0.0;
                if (Math.Abs(ry) < 1e-6) ry = 0.0;
                DrawArrowToPoint(canvas, p, rx, ry, ReactionArrowPx, gapPx: 24.0, RenderStyles.Reaction);
            }

            // 5. Knoten mit T03-Namen
            foreach (var n in model.Nodes)
            {
                var p = Deformed(n);
                var dot = new Ellipse
                {
                    Width = 9, Height = 9,
                    Fill = RenderStyles.NodeFill,
                    Stroke = RenderStyles.NodeStroke,
                    StrokeThickness = 1.0
                };
                Canvas.SetLeft(dot, p.X - 4.5);
                Canvas.SetTop(dot, p.Y - 4.5);
                canvas.Children.Add(dot);

                var name = new TextBlock { Text = crane.NameOf(n), Foreground = RenderStyles.NodeLabel, FontSize = 10 };
                Canvas.SetLeft(name, p.X + 6);
                Canvas.SetTop(name, p.Y - 16);
                canvas.Children.Add(name);
            }

            // 6. Laufkatze auf der verformten Laufbahn + Lastpfeil
            DrawTrolley(canvas, crane, state, Deformed);

            // 7. Bildinfo (damit exportierte Bilder ohne Bildunterschrift eindeutig sind)
            var info = new TextBlock
            {
                Text = $"{crane.Name}  ·  F = {state.Load / 1000.0:0} kN  ·  x = {state.Position:0.00} m  ·  Überhöhung {deformScale:0}×",
                Foreground = RenderStyles.Dimension,
                FontSize = 12
            };
            Canvas.SetLeft(info, 10);
            Canvas.SetTop(info, 8);
            canvas.Children.Add(info);
        }

        /// <summary>
        /// Pfeil, dessen Spitze auf den Punkt zeigt (Lagerreaktion drückt auf den Knoten).
        /// Nutzt VectorArrow.AddForceArrow aus T03, der Startpunkt wird zurückgerechnet.
        /// </summary>
        public static void DrawArrowToPoint(Canvas canvas, Point target, double fxKn, double fyKn, double lengthPx, double gapPx, Brush color)
        {
            double norm = Math.Sqrt(fxKn * fxKn + fyKn * fyKn);
            if (norm < 1e-6) return;

            double ux = fxKn / norm;
            double uy = -fyKn / norm; // Bildschirm-Y nach unten
            var start = new Point(target.X - ux * (lengthPx + gapPx), target.Y - uy * (lengthPx + gapPx));
            VectorArrow.AddForceArrow(canvas, start, fxKn, fyKn, lengthPx, color);

            // VectorArrow (T03) beschriftet an der Spitze; die Spitze sitzt hier am Knoten bzw. an der Laufkatze
            // und würde Symbol und Beschriftung überdecken -> Beschriftung ans freie Pfeilende verschieben
            if (canvas.Children.Count > 0 && canvas.Children[canvas.Children.Count - 1] is TextBlock label)
            {
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(label, start.X - ux * 10 - label.DesiredSize.Width / 2);
                Canvas.SetTop(label, start.Y - uy * 10 - label.DesiredSize.Height / 2);
            }
        }

        /// <summary>
        /// Lagersymbole wie in T03 (orange). Zusätzlich das Wandlager (nur X fest), das in T03 nicht darstellbar war.
        /// </summary>
        private static void DrawSupport(Canvas canvas, Point p, bool fixX, bool fixY)
        {
            const double h = 18.0;
            const double w = 14.0;

            if (fixY)
            {
                canvas.Children.Add(new Polygon
                {
                    Points = new PointCollection { p, new Point(p.X - w / 2, p.Y + h), new Point(p.X + w / 2, p.Y + h) },
                    Stroke = RenderStyles.SupportStroke,
                    Fill = RenderStyles.SupportFill,
                    StrokeThickness = 1.5
                });

                if (fixX)
                {
                    // Festlager: Schraffur
                    for (double x = p.X - w / 2 - 2; x <= p.X + w / 2 + 4; x += 5)
                        canvas.Children.Add(new Line { X1 = x, Y1 = p.Y + h, X2 = x - 5, Y2 = p.Y + h + 6, Stroke = RenderStyles.SupportStroke, StrokeThickness = 1.0 });
                }
                else
                {
                    // Loselager: Rollenspur wie in T03
                    canvas.Children.Add(new Line { X1 = p.X - w / 2 - 2, Y1 = p.Y + h + 3, X2 = p.X + w / 2 + 2, Y2 = p.Y + h + 3, Stroke = RenderStyles.SupportStroke, StrokeThickness = 1.5 });
                }
            }
            else
            {
                // Wandlager (nur X fest): Dreieck liegt links vom Knoten, Rollenspur senkrecht
                canvas.Children.Add(new Polygon
                {
                    Points = new PointCollection { p, new Point(p.X - h, p.Y - w / 2), new Point(p.X - h, p.Y + w / 2) },
                    Stroke = RenderStyles.SupportStroke,
                    Fill = RenderStyles.SupportFill,
                    StrokeThickness = 1.5
                });
                canvas.Children.Add(new Line { X1 = p.X - h - 3, Y1 = p.Y - w / 2 - 2, X2 = p.X - h - 3, Y2 = p.Y + w / 2 + 2, Stroke = RenderStyles.SupportStroke, StrokeThickness = 1.5 });
            }
        }

        private static void DrawTrolley(Canvas canvas, PortalCrane crane, CraneState state, Func<Node, Point> deformed)
        {
            var (k, xi) = crane.LocateOnTrack(state.Position);
            var a = deformed(crane.TrackNodes[k]);
            var b = deformed(crane.TrackNodes[k + 1]);
            var p = new Point(a.X + xi * (b.X - a.X), a.Y + xi * (b.Y - a.Y));

            const double bw = 34, bh = 12, r = 4;
            bool hanging = crane.Track == TrackSide.Bottom;

            // Obergurt: Katze fährt oben auf; Untergurt: Katze hängt darunter
            double top = hanging ? p.Y + 2 : p.Y - bh - 2 * r - 2;
            var body = new Rectangle
            {
                Width = bw, Height = bh,
                Fill = RenderStyles.Trolley,
                Stroke = Brushes.White,
                StrokeThickness = 1.0,
                RadiusX = 2, RadiusY = 2
            };
            Canvas.SetLeft(body, p.X - bw / 2);
            Canvas.SetTop(body, hanging ? top + 2 * r : top);
            canvas.Children.Add(body);

            foreach (double dx in new[] { -bw / 3, bw / 3 })
            {
                var wheel = new Ellipse { Width = 2 * r, Height = 2 * r, Fill = Brushes.Gray };
                Canvas.SetLeft(wheel, p.X + dx - r);
                Canvas.SetTop(wheel, hanging ? p.Y : p.Y - 2 * r - 1);
                canvas.Children.Add(wheel);
            }

            double loadKn = state.Load / 1000.0;
            var anchor = hanging ? new Point(p.X, top + 2 * r + bh) : new Point(p.X, top);
            if (hanging)
                VectorArrow.AddForceArrow(canvas, anchor, 0.0, -loadKn, LoadArrowPx, RenderStyles.Load);         // Last hängt nach unten
            else
                DrawArrowToPoint(canvas, anchor, 0.0, -loadKn, LoadArrowPx, gapPx: 2.0, RenderStyles.Load);   // Last drückt von oben
        }
    }
}
