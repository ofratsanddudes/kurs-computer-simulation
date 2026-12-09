using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using SFunctionSimulation.Core;
using SFunctionSimulation.Models;
using SFunctionSimulation.Solvers;
using ScottPlot;

namespace SFunctionSimulation
{
    public partial class MainWindow : Window
    {
        // Ergebnis eines Simulationslaufs
        private sealed class SimResult
        {
            public List<double> T { get; } = new();
            public List<double> Theta { get; } = new();
            public List<double> UA { get; } = new();
            public List<double> URaw { get; } = new();
            public List<double> Xi { get; } = new();
            public bool Diverged { get; set; }
            public double DivergenceTime { get; set; }
        }

        private const double LoadStart = 1.5;
        private const double LoadEnd = 2.3;
        private const double TEnd = 4.0;

        public MainWindow()
        {
            InitializeComponent();

            // Nur EINMAL aufrufen: ShowLegend(Edge) fügt bei jedem Aufruf ein neues Legenden-Panel hinzu,
            // Plot.Clear() entfernt nur die Kurven, nicht die Panels.
            foreach (var plot in new[] { PlotPosition.Plot, PlotActuator.Plot })
            {
                ApplyDarkTheme(plot);
                plot.ShowLegend(ScottPlot.Edge.Right);
            }
            Loaded += (s, e) => RunSimulation();
        }

        private void StartSimulation_Click(object sender, RoutedEventArgs e)
        {
            RunSimulation();
        }

        // Texteingabe -> Zahl (Komma oder Punkt), sonst Standardwert
        private static double ParseOr(string text, double fallback)
        {
            text = text.Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
        }

        private void RunSimulation()
        {
            double wTarget = ParseOr(TargetAngleBox.Text, 10.0);
            double mDisturbance = ParseOr(LoadTorqueBox.Text, 2.5);
            double dt = ParseOr(StepSizeBox.Text, 0.5) / 1000.0; // ms -> s
            if (dt <= 0) dt = 0.0005;
            bool useEuler = SolverBox.SelectedIndex == 0;   // 0 = Euler, 1 = RK4
            bool showClamped = AntiWindupCheck.IsChecked ?? true;

            // Aufgabe 1.3: beide Konfigurationen rechnen
            var withAw = Simulate(true, wTarget, mDisturbance, dt, useEuler);
            var withoutAw = Simulate(false, wTarget, mDisturbance, dt, useEuler);

            var main = showClamped ? withAw : withoutAw;
            UpdateMetrics(main, wTarget);

            // Statuszeile: stabil oder numerisch instabil
            string solverName = useEuler ? "Euler" : "RK4";
            if (withAw.Diverged || withoutAw.Diverged)
            {
                double tDiv = withAw.Diverged ? withAw.DivergenceTime : withoutAw.DivergenceTime;
                StatusNote.Text = $"{solverName}, h = {dt * 1000:F1} ms: numerisch INSTABIL (divergiert bei t ≈ {tDiv:F2} s)";
                StatusNote.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0x6B, 0x6B));
            }
            else
            {
                StatusNote.Text = $"{solverName}, h = {dt * 1000:F1} ms: stabil";
                StatusNote.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4E, 0xC9, 0xB0));
            }

            UpdatePlots(withAw, withoutAw, main, wTarget);
        }

        /// <summary>
        /// Simuliert den geregelten Motor mit gewähltem Solver. Bricht ab, sobald der Zustand divergiert
        /// (NaN/Inf oder |x| &gt; 1e6), damit ScottPlot keine unendlichen Werte zeichnen muss.
        /// </summary>
        private static SimResult Simulate(bool antiWindup, double wTarget, double mDisturbance, double dt, bool useEuler)
        {
            var motor = new DCMotorWithAntiWindup { AntiWindupEnabled = antiWindup };
            var r = new SimResult();

            int steps = (int)Math.Round(TEnd / dt);
            double[] x = new double[4]; // [iA, omega, theta, xi]
            double[] u = new double[2];

            for (int k = 0; k <= steps; k++)
            {
                double t = k * dt;
                u[0] = wTarget;                                                      // Sollwert
                u[1] = (t >= LoadStart && t <= LoadEnd) ? mDisturbance : 0.0;        // Störlast nur 1,5–2,3 s

                // Messwerte für die Plots speichern
                var y = motor.ComputeOutputs(t, x, u);
                r.T.Add(t);
                r.Theta.Add(y[0]);
                r.UA.Add(y[3]);
                r.URaw.Add(y[4]);
                r.Xi.Add(y[5]);

                if (k == steps) break;

                // ein Zeitschritt t -> t + h mit dem gewählten Solver
                x = useEuler
                    ? EulerExplicitSolver.Step(motor, t, x, u, dt)
                    : RungeKutta4Solver.Step(motor, t, x, u, dt);

                // Rechnung explodiert -> abbrechen
                if (x.Any(v => !double.IsFinite(v) || Math.Abs(v) > 1e6))
                {
                    r.Diverged = true;
                    r.DivergenceTime = t + dt;
                    break;
                }
            }
            return r;
        }

        private void UpdateMetrics(SimResult r, double wTarget)
        {
            double maxThetaAfterLoad = double.NegativeInfinity;
            for (int i = 0; i < r.T.Count; i++)
            {
                if (r.T[i] >= LoadEnd && r.Theta[i] > maxThetaAfterLoad)
                    maxThetaAfterLoad = r.Theta[i];
            }
            // Überschwingen in % des Sollwerts; bei w ≈ 0 ist das nicht definiert -> absolut in rad anzeigen
            double overshootAbs = Math.Max(0.0, maxThetaAfterLoad - wTarget);
            string overshootText = Math.Abs(wTarget) > 1e-9
                ? $"{overshootAbs / Math.Abs(wTarget) * 100.0:F1} %"
                : $"{overshootAbs:F2} rad (w = 0)";
            double maxXi = r.Xi.Select(Math.Abs).Max();

            // 2-%-Einschwingzeit nach Lastwegfall
            double band = Math.Max(0.02 * Math.Abs(wTarget), 1e-3);
            int loadEndIndex = r.T.FindIndex(t => t >= LoadEnd);
            string settlingDisplay = "nicht erreicht";
            if (!r.Diverged && loadEndIndex >= 0 && Math.Abs(r.Theta[^1] - wTarget) <= band)
            {
                int idx = r.T.Count - 1;
                while (idx > loadEndIndex && Math.Abs(r.Theta[idx - 1] - wTarget) <= band) idx--;
                settlingDisplay = $"{r.T[idx] - LoadEnd:F2} s";
            }

            OvershootText.Text = $"Überschwingen (nach Last): {overshootText}";
            MaxXiText.Text = $"Max. |x_i|: {maxXi:F2}";
            SettlingText.Text = $"Einschwingzeit (2 %): {settlingDisplay}";
        }

        private void UpdatePlots(SimResult withAw, SimResult withoutAw, SimResult main, double wTarget)
        {
            // Plot 1: Drehwinkel MIT vs. OHNE Anti-Windup
            PlotPosition.Plot.Clear();
            PlotPosition.Plot.Title("Drehwinkel theta(t): MIT vs. OHNE Anti-Windup");
            PlotPosition.Plot.Axes.Left.Label.Text = "Winkel [rad]";
            PlotPosition.Plot.Axes.Bottom.Label.Text = "Zeit [s]";

            var spW = PlotPosition.Plot.Add.Scatter(new[] { 0.0, TEnd }, new[] { wTarget, wTarget });
            spW.LegendText = "Sollwert w";
            spW.LineColor = ScottPlot.Color.FromHex("#9E9E9E");
            spW.LinePattern = ScottPlot.LinePattern.Dotted;
            spW.LineWidth = 2;
            spW.MarkerSize = 0;

            var spAw = PlotPosition.Plot.Add.Scatter(withAw.T.ToArray(), withAw.Theta.ToArray());
            spAw.LegendText = "theta mit Clamping";
            spAw.LineColor = ScottPlot.Color.FromHex("#4FA3FF");
            spAw.LineWidth = 2.5f;
            spAw.MarkerSize = 0;

            var spNoAw = PlotPosition.Plot.Add.Scatter(withoutAw.T.ToArray(), withoutAw.Theta.ToArray());
            spNoAw.LegendText = "theta ohne Anti-Windup";
            spNoAw.LineColor = ScottPlot.Color.FromHex("#FF6B6B");
            spNoAw.LinePattern = ScottPlot.LinePattern.Dashed;
            spNoAw.LineWidth = 2;
            spNoAw.MarkerSize = 0;

            PlotPosition.Plot.Axes.AutoScale();
            PlotPosition.Refresh();

            // Plot 2: Aktorsignale & Integrator des gewählten Laufs
            double[] t = main.T.ToArray();
            PlotActuator.Plot.Clear();
            PlotActuator.Plot.Title(ReferenceEquals(main, withAw)
                ? "u_A, u_raw & x_i (mit Anti-Windup)"
                : "u_A, u_raw & x_i (ohne Anti-Windup)");
            PlotActuator.Plot.Axes.Left.Label.Text = "Spannung [V] / Integrator";
            PlotActuator.Plot.Axes.Bottom.Label.Text = "Zeit [s]";

            var spUa = PlotActuator.Plot.Add.Scatter(t, main.UA.ToArray());
            spUa.LegendText = "u_A (gesättigt)";
            spUa.LineColor = ScottPlot.Color.FromHex("#FF6B6B");
            spUa.LineWidth = 2;
            spUa.MarkerSize = 0;

            var spUraw = PlotActuator.Plot.Add.Scatter(t, main.URaw.ToArray());
            spUraw.LegendText = "u_raw (ungesättigt)";
            spUraw.LineColor = ScottPlot.Color.FromHex("#FFB454");
            spUraw.LineWidth = 1.5f;
            spUraw.MarkerSize = 0;

            var spXi = PlotActuator.Plot.Add.Scatter(t, main.Xi.ToArray());
            spXi.LegendText = "Integrator x_i (rechte Achse)";
            spXi.LineColor = ScottPlot.Color.FromHex("#2EC4B6");
            spXi.LineWidth = 2f;
            spXi.MarkerSize = 0;
            spXi.Axes.YAxis = PlotActuator.Plot.Axes.Right; // eigene Skala, sonst bei ~0 unsichtbar

            PlotActuator.Plot.Axes.Right.Label.Text = "Integrator x_i";
            PlotActuator.Plot.Axes.AutoScale();

            // Spannungsachse auf ±2*U_max begrenzen: u_A sichtbar, u_raw läuft bei Sättigung aus dem Bild
            double uLim = 2.0 * new DCMotorWithAntiWindup().UMax;
            PlotActuator.Plot.Axes.SetLimitsY(-uLim, uLim, PlotActuator.Plot.Axes.Left);
            PlotActuator.Refresh();
        }

        private static void ApplyDarkTheme(Plot plot)
        {
            plot.FigureBackground.Color = ScottPlot.Color.FromHex("#252526");
            plot.DataBackground.Color = ScottPlot.Color.FromHex("#1E1E1E");
            plot.Axes.Color(ScottPlot.Color.FromHex("#D7D7D7"));
            plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#3A3A3A");
            plot.Legend.BackgroundColor = ScottPlot.Color.FromHex("#2D2D2D");
            plot.Legend.FontColor = ScottPlot.Color.FromHex("#E0E0E0");
            plot.Legend.OutlineColor = ScottPlot.Color.FromHex("#4A4A4A");
        }
    }
}
