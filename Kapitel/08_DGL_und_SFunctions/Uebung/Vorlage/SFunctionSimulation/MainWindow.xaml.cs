using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using SFunctionSimulation.Models;
using SFunctionSimulation.Solvers;
using ScottPlot;

namespace SFunctionSimulation
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => RunSimulation();
        }

        private void StartSimulation_Click(object sender, RoutedEventArgs e)
        {
            RunSimulation();
        }

        private void RunSimulation()
        {
            // Initialisierungs-Guard gegen vorzeitige UI-Events während InitializeComponent()
            if (!IsLoaded || PlotPosition == null || PlotActuator == null) return;

            if (!double.TryParse(TargetPosBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double wTarget))
                wTarget = 1.0;
            if (!double.TryParse(DisturbanceForceBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double fDisturbance))
                fDisturbance = 0.0;

            bool antiWindup = AntiWindupCheck.IsChecked ?? true;

            var sled = new LinearSledWithAntiWindup
            {
                AntiWindupEnabled = antiWindup
            };

            // Simulationsparameter
            double dt = 0.001; // 1 ms
            double tEnd = 4.0; // 4 s
            int steps = (int)(tEnd / dt);

            var timeList = new List<double>(steps);
            var wList = new List<double>(steps);
            var posList = new List<double>(steps);
            var uSatList = new List<double>(steps);
            var uRawList = new List<double>(steps);
            var xiList = new List<double>(steps);

            // Anfangszustand [x, v, x_i]
            double[] x = new double[3];
            double[] u = new double[2];

            for (int k = 0; k < steps; k++)
            {
                double t = k * dt;

                // Sollposition
                u[0] = wTarget;

                // Optionale externe Störkraft zwischen 2.0 s und 2.8 s
                u[1] = (t >= 2.0 && t <= 2.8) ? fDisturbance : 0.0;

                var y = sled.ComputeOutputs(t, x, u);

                timeList.Add(t);
                wList.Add(wTarget);
                posList.Add(y[0]);
                xiList.Add(y[2]);
                uSatList.Add(y[3]);
                uRawList.Add(y[4]);

                // RK4 Integrationsschritt
                x = RungeKutta4Solver.Step(sled, t, x, u, dt);
            }

            // Auswertung: Überschwingen bezogen auf Sollposition wTarget
            double maxPos = posList.Max();
            double overshoot = Math.Abs(wTarget) > 1e-9
                ? Math.Max(0.0, (maxPos - wTarget) / Math.Abs(wTarget) * 100.0)
                : 0.0;
            double maxXi = xiList.Select(Math.Abs).Max();

            // 2-%-Einschwingzeit nach Simulationsstart bzw. Störungsende
            double evalStart = Math.Abs(fDisturbance) > 1e-9 ? 2.8 : 0.0;
            double band = Math.Max(0.02 * Math.Abs(wTarget), 1e-3);
            int evalStartIndex = timeList.FindIndex(t => t >= evalStart);
            string settlingDisplay = "nicht erreicht";
            if (evalStartIndex >= 0 && Math.Abs(posList[^1] - wTarget) <= band)
            {
                int settledIndex = timeList.Count - 1;
                while (settledIndex > evalStartIndex && Math.Abs(posList[settledIndex - 1] - wTarget) <= band)
                {
                    settledIndex--;
                }
                double settlingDuration = timeList[settledIndex] - evalStart;
                settlingDisplay = $"{settlingDuration:F2} s";
            }

            OvershootText.Text = $"Überschwingen: {overshoot:F1} %";
            MaxXiText.Text = $"Max. |x_i|: {maxXi:F2} m·s";
            SettlingText.Text = $"Einschwingzeit (2 %): {settlingDisplay}";
            StatusNote.Text = antiWindup ? "Anti-Windup aktiv (Clamping)" : "Ohne Anti-Windup (Windup aktiv!)";
            StatusNote.Foreground = antiWindup ? System.Windows.Media.Brushes.ForestGreen : System.Windows.Media.Brushes.Crimson;

            // ScottPlot 5 Visualisierung
            // TODO [Stufe 1 - Aufgabe 1.3]:
            // Führen Sie in RunSimulation() parallel einen zweiten Simulationslauf mit AntiWindupEnabled = false durch
            // und übergeben Sie dessen Positions-Verlauf x(t) als zusätzliche Kurve (rot gestrichelt) an UpdatePlots(...),
            // damit beide Varianten (MIT vs. OHNE Clamping) direkt übereinander im selben Diagramm verglichen werden können!

            // TODO [Stufe 2 - Track A]:
            // Ergänzen Sie eine Auswahl für den Solver (Euler RK1, Heun RK2, RK4) und die Schrittweite h
            // sowie ein mehrstufiges Lastprofil (Sollwertsprünge + externe Störkraft).

            // TODO [Stufe 2 - Track B]:
            // Ergänzen Sie einen Modus-Umschalter für Track B (1D-Drohnen-/Lander-Höhenregelung mit Windböe),
            // um Höhe z(t), Sollhöhe z_soll(t), Schubkraft F_Schub(t) und Integrator x_i(t) darzustellen!

            UpdatePlots(timeList.ToArray(), wList.ToArray(), posList.ToArray(), uSatList.ToArray(), uRawList.ToArray(), xiList.ToArray());
        }

        private void UpdatePlots(double[] t, double[] w, double[] pos, double[] uSat, double[] uRaw, double[] xi)
        {
            // Plot 1: Position
            PlotPosition.Plot.Clear();
            PlotPosition.Plot.Title("Schlittenposition x(t) vs. Sollwert w(t)");
            PlotPosition.Plot.Axes.Left.Label.Text = "Position [m]";
            PlotPosition.Plot.Axes.Bottom.Label.Text = "Zeit [s]";

            var spW = PlotPosition.Plot.Add.Scatter(t, w);
            spW.LegendText = "Sollwert w(t)";
            spW.LineColor = ScottPlot.Colors.Gray;
            spW.LinePattern = ScottPlot.LinePattern.Dashed;
            spW.LineWidth = 2;
            spW.MarkerSize = 0;

            var spPos = PlotPosition.Plot.Add.Scatter(t, pos);
            spPos.LegendText = "Istposition x(t)";
            spPos.LineColor = ScottPlot.Colors.Blue;
            spPos.LineWidth = 2.5f;
            spPos.MarkerSize = 0;

            PlotPosition.Plot.ShowLegend();
            PlotPosition.Plot.Axes.AutoScale();
            PlotPosition.Refresh();

            // Plot 2: Aktorsignale & Integrator
            PlotActuator.Plot.Clear();
            PlotActuator.Plot.Title("Stellkraft u(t), Rohstellkraft u_raw(t) & Integrator x_i(t)");
            PlotActuator.Plot.Axes.Left.Label.Text = "Kraft [N] / Integrator [m·s]";
            PlotActuator.Plot.Axes.Bottom.Label.Text = "Zeit [s]";

            var spUsat = PlotActuator.Plot.Add.Scatter(t, uSat);
            spUsat.LegendText = "Stellkraft u (gesättigt)";
            spUsat.LineColor = ScottPlot.Colors.Red;
            spUsat.LineWidth = 2;
            spUsat.MarkerSize = 0;

            var spUraw = PlotActuator.Plot.Add.Scatter(t, uRaw);
            spUraw.LegendText = "Rohsignal u_raw (ungesättigt)";
            spUraw.LineColor = ScottPlot.Colors.Orange;
            spUraw.LineWidth = 1.5f;
            spUraw.MarkerSize = 0;

            var spXi = PlotActuator.Plot.Add.Scatter(t, xi);
            spXi.LegendText = "Integrator x_i";
            spXi.LineColor = ScottPlot.Colors.DarkCyan;
            spXi.LineWidth = 1.5f;
            spXi.MarkerSize = 0;

            PlotActuator.Plot.ShowLegend();
            PlotActuator.Plot.Axes.AutoScale();
            PlotActuator.Refresh();
        }
    }
}
