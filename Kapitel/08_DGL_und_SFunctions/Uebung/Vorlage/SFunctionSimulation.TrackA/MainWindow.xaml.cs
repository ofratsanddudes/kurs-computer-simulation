using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using SFunctionSimulation.TrackA.Analysis;
using SFunctionSimulation.TrackA.Solvers;
using ScottPlot;
using ScottPlot.WPF;

namespace SFunctionSimulation.TrackA
{
    public partial class MainWindow : Window
    {
        // Kurvenfarben für den dunklen Hintergrund
        private static readonly ScottPlot.Color CBlue = ScottPlot.Color.FromHex("#4FA3FF");
        private static readonly ScottPlot.Color CRed = ScottPlot.Color.FromHex("#FF6B6B");
        private static readonly ScottPlot.Color COrange = ScottPlot.Color.FromHex("#FFB454");
        private static readonly ScottPlot.Color CTeal = ScottPlot.Color.FromHex("#2EC4B6");
        private static readonly ScottPlot.Color CGray = ScottPlot.Color.FromHex("#9E9E9E");
        private static readonly ScottPlot.Color CYellow = ScottPlot.Color.FromHex("#E5C07B");
        private static readonly ScottPlot.Color CPurple = ScottPlot.Color.FromHex("#C678DD");

        private static readonly SolidColorBrush OkBrush = new(System.Windows.Media.Color.FromRgb(0x4E, 0xC9, 0xB0));
        private static readonly SolidColorBrush ErrorBrush = new(System.Windows.Media.Color.FromRgb(0xFF, 0x6B, 0x6B));

        private readonly List<LoadProfile> _profiles = new()
        {
            LoadProfile.MultiStage(),
            LoadProfile.Continuous(0.6),
            LoadProfile.None()
        };

        public MainWindow()
        {
            InitializeComponent();

            LoadProfileBox.ItemsSource = _profiles;
            LoadProfileBox.SelectedIndex = 0;

            SolverBox.ItemsSource = Enum.GetValues<SolverType>().Select(OdeSolver.DisplayName).ToList();
            SolverBox.SelectedIndex = (int)SolverType.RungeKutta4;

            BenchmarkScenarioBox.ItemsSource = new[]
            {
                "Glatt: w = 0,5 rad, keine Last (keine Sättigung)",
                "Mehrstufen-Lastprofil mit Clamping & Derating (w = 2 rad)"
            };
            BenchmarkScenarioBox.SelectedIndex = 0;

            // Theme und Legende nur EINMAL setzen: ShowLegend(Edge) fügt bei jedem Aufruf ein neues Panel hinzu.
            foreach (var plot in AllPlots().Select(p => p.Plot))
            {
                ApplyDarkTheme(plot);
                plot.ShowLegend(Edge.Right);
            }

            Loaded += (s, e) => RunSimulation();
        }

        private IEnumerable<WpfPlot> AllPlots()
            => new[] { PlotTheta, PlotVoltage, PlotCurrent, PlotTemperature, PlotConvergence };

        // ------------------------------------------------------------------ Eingaben

        private static double ParseOr(string text, double fallback)
        {
            text = text.Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
        }

        private SimulationSettings ReadSettings()
        {
            double h = ParseOr(StepSizeBox.Text, 0.5) / 1000.0;
            double tEnd = ParseOr(EndTimeBox.Text, 8.0);
            return new SimulationSettings
            {
                Setpoint = ParseOr(SetpointBox.Text, 2.0),
                Load = _profiles[Math.Max(0, LoadProfileBox.SelectedIndex)],
                Solver = (SolverType)Math.Max(0, SolverBox.SelectedIndex),
                StepSize = h > 0 ? h : 0.0005,
                EndTime = tEnd > 0 ? tEnd : 8.0,
                AntiWindup = AntiWindupCheck.IsChecked ?? true,
                Derating = DeratingCheck.IsChecked ?? true
            };
        }

        // ------------------------------------------------------------------ Simulation

        private void RunSimulation_Click(object sender, RoutedEventArgs e) => RunSimulation();

        private void ThetaZoom_Click(object sender, RoutedEventArgs e) => RunSimulation();

        private void RunSimulation()
        {
            var settings = ReadSettings();
            var main = SimulationRunner.Run(settings);   // Hauptlauf mit den gewählten Einstellungen

            // Vergleichsläufe: gleicher Lauf ohne Anti-Windup bzw. ohne Derating

            SimulationTrace? noAntiWindup = null, noDerating = null;
            if (CompareCheck.IsChecked == true)
            {
                if (settings.AntiWindup)
                {
                    var s = settings.Clone();
                    s.AntiWindup = false;
                    noAntiWindup = SimulationRunner.Run(s);
                }
                if (settings.Derating)
                {
                    var s = settings.Clone();
                    s.Derating = false;
                    noDerating = SimulationRunner.Run(s);
                }
            }

            UpdateMetrics(main, settings);
            DrawTheta(main, noAntiWindup);
            DrawVoltage(main);
            DrawCurrent(main);
            DrawTemperature(main, noDerating);
        }

        private void UpdateMetrics(SimulationTrace tr, SimulationSettings s)
        {
            double t80 = tr.TimeTemperatureExceeds(80.0);
            TempText.Text = $"T_Cu,max: {tr.MaxTemperature:F1} °C";
            WarnText.Text = double.IsNaN(t80) ? "T_Cu > 80 °C: nie" : $"T_Cu > 80 °C ab t = {t80:F2} s";
            XiText.Text = $"max. |x_i|: {tr.MaxAbsIntegrator:F2}";
            ThetaText.Text = $"θ(t_end) = {tr.Theta[^1]:F2} rad (Soll {s.Setpoint:F2})";

            string solver = OdeSolver.DisplayName(s.Solver);
            if (tr.Diverged)
            {
                StatusNote.Text = $"{solver}, h = {s.StepSize * 1000:0.###} ms: numerisch INSTABIL (divergiert bei t ≈ {tr.DivergenceTime:F2} s)";
                StatusNote.Foreground = ErrorBrush;
            }
            else
            {
                StatusNote.Text = $"{solver}, h = {s.StepSize * 1000:0.###} ms: stabil";
                StatusNote.Foreground = OkBrush;
            }
        }

        // ------------------------------------------------------------------ Plots

        private static ScottPlot.Plottables.Scatter AddLine(Plot plot, IList<double> x, IList<double> y, ScottPlot.Color color,
            string legend, float width = 2f, LinePattern? pattern = null)
        {
            var sp = plot.Add.Scatter(x.ToArray(), y.ToArray());
            sp.LegendText = legend;
            sp.LineColor = color;
            sp.LineWidth = width;
            sp.MarkerSize = 0;
            if (pattern.HasValue) sp.LinePattern = pattern.Value;
            return sp;
        }

        private static void Prepare(WpfPlot wpf, string title, string yLabel, string? rightLabel = null)
        {
            var plot = wpf.Plot;
            plot.Clear();
            plot.Title(title);
            plot.Axes.Left.Label.Text = yLabel;
            plot.Axes.Bottom.Label.Text = "Zeit [s]";
            plot.Axes.Right.Label.Text = rightLabel ?? "";
        }

        private void DrawTheta(SimulationTrace tr, SimulationTrace? noAw)
        {
            // Plot links oben: Winkel, Sollwert, Vergleich ohne Anti-Windup
            Prepare(PlotTheta, "Drehwinkel θ(t)", "Winkel [rad]");
            var p = PlotTheta.Plot;
            AddLine(p, tr.Time, tr.Setpoint, CGray, "Sollwert w", 1.5f, LinePattern.Dotted);
            if (noAw != null) AddLine(p, noAw.Time, noAw.Theta, CRed, "θ ohne Anti-Windup", 1.8f, LinePattern.Dashed);
            AddLine(p, tr.Time, tr.Theta, CBlue, "θ (aktuelle Einstellung)", 2.5f);
            p.Axes.AutoScale();

            // Optionaler Zoom auf den Bereich zwischen 0 und Sollwert (± Rand). Kurventeile außerhalb laufen aus dem Bild.
            if (ThetaZoomCheck.IsChecked == true)
            {
                double w = tr.Setpoint[0];
                double margin = Math.Max(1.0, 0.5 * Math.Abs(w));
                p.Axes.SetLimitsY(Math.Min(0.0, w) - margin, Math.Max(0.0, w) + margin);
            }
            PlotTheta.Refresh();
        }

        private void DrawVoltage(SimulationTrace tr)
        {
            // Plot rechts oben: Spannung, Grenze ±u_max(T), Integrator auf rechter Achse
            Prepare(PlotVoltage, "Stellspannung u_A(t), Grenze u_max(T_Cu) & Integrator x_i", "Spannung [V]", "Integrator x_i");
            var p = PlotVoltage.Plot;
            AddLine(p, tr.Time, tr.VoltageLimit, CGray, "±u_max(T_Cu)", 1.5f, LinePattern.Dashed);
            AddLine(p, tr.Time, tr.VoltageLimit.Select(v => -v).ToList(), CGray, "", 1.5f, LinePattern.Dashed);
            AddLine(p, tr.Time, tr.Voltage, CRed, "u_A (gesättigt)", 2f);
            var xi = AddLine(p, tr.Time, tr.Integrator, CTeal, "x_i (rechte Achse)", 1.8f);
            xi.Axes.YAxis = p.Axes.Right;
            p.Axes.AutoScale();
            PlotVoltage.Refresh();
        }

        private void DrawCurrent(SimulationTrace tr)
        {
            // Plot links unten: Strom und Lastmoment (rechte Achse)
            Prepare(PlotCurrent, "Ankerstrom i_A(t) & Störlast M_last(t)", "Strom [A]", "Lastmoment [Nm]");
            var p = PlotCurrent.Plot;
            AddLine(p, tr.Time, tr.Current, COrange, "i_A", 2f);
            var m = AddLine(p, tr.Time, tr.LoadTorque, CPurple, "M_last (rechte Achse)", 1.5f, LinePattern.Dashed);
            m.Axes.YAxis = p.Axes.Right;
            p.Axes.AutoScale();
            PlotCurrent.Refresh();
        }

        private void DrawTemperature(SimulationTrace tr, SimulationTrace? noDerating)
        {
            // Plot rechts unten: Temperatur mit 80/120-°C-Linien, Vergleich ohne Derating
            Prepare(PlotTemperature, "Wicklungstemperatur T_Cu(t)", "Temperatur [°C]");
            var p = PlotTemperature.Plot;
            double t0 = tr.Time[0], t1 = tr.Time[^1];
            AddLine(p, new[] { t0, t1 }, new[] { 80.0, 80.0 }, CYellow, "T_warn = 80 °C", 1.2f, LinePattern.Dotted);
            AddLine(p, new[] { t0, t1 }, new[] { 120.0, 120.0 }, CRed, "T_crit = 120 °C", 1.2f, LinePattern.Dotted);
            if (noDerating != null) AddLine(p, noDerating.Time, noDerating.Temperature, CGray, "T_Cu ohne Derating", 1.8f, LinePattern.Dashed);
            AddLine(p, tr.Time, tr.Temperature, COrange, "T_Cu (aktuelle Einstellung)", 2.5f);
            p.Axes.AutoScale();
            PlotTemperature.Refresh();
        }

        // ------------------------------------------------------------------ Benchmark (A.1 / A.4)

        private async void RunBenchmark_Click(object sender, RoutedEventArgs e)
        {
            // Schrittweiten aus dem Textfeld lesen (ms -> s, auf Vielfache von h_ref runden)
            var steps = BenchmarkStepsBox.Text
                .Split(new[] { ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => ParseOr(t, double.NaN) / 1000.0)
                .Where(h => double.IsFinite(h) && h > 0)
                .Select(h => Math.Round(h / SolverBenchmark.ReferenceStepSize) * SolverBenchmark.ReferenceStepSize) // auf Vielfaches von h_ref
                .Where(h => h > 0)
                .Distinct()
                .ToList();
            if (steps.Count == 0) steps = SolverBenchmark.DefaultStepSizes.ToList();

            var scenario = BenchmarkScenarioBox.SelectedIndex == 0
                ? SolverBenchmark.SmoothScenario()
                : new SimulationSettings();

            BenchmarkButton.IsEnabled = false;
            BenchmarkButton.Content = "rechnet …";
            try
            {
                var rows = await Task.Run(() => SolverBenchmark.Run(scenario, steps));   // im Hintergrund, UI bleibt bedienbar
                BenchmarkGrid.ItemsSource = rows;
                DrawConvergence(rows);
            }
            finally
            {
                BenchmarkButton.IsEnabled = true;
                BenchmarkButton.Content = "Benchmark starten";
            }
        }

        private void DrawConvergence(List<BenchmarkRow> rows)
        {
            var p = PlotConvergence.Plot;
            p.Clear();
            p.Title("Konvergenz (log–log): Steigung = Ordnung p");
            p.Axes.Bottom.Label.Text = "log10( h / ms )";
            p.Axes.Left.Label.Text = "log10( max. Winkelfehler / rad )";
            p.Axes.Right.Label.Text = "";

            var colors = new Dictionary<SolverType, ScottPlot.Color>
            {
                [SolverType.EulerRK1] = CRed,
                [SolverType.HeunRK2] = COrange,
                [SolverType.RungeKutta4] = CBlue
            };

            // pro Solver eine Linie: x = log10(h), y = log10(Fehler) -> Steigung = Ordnung p
            foreach (var group in rows.Where(r => !r.Diverged && r.MaxAngleError > 0).GroupBy(r => r.Solver))
            {
                var xs = group.Select(r => Math.Log10(r.StepSize * 1000)).ToArray();
                var ys = group.Select(r => Math.Log10(r.MaxAngleError)).ToArray();
                var sp = p.Add.Scatter(xs, ys);
                sp.LegendText = $"{OdeSolver.DisplayName(group.Key)} (Theorie p = {OdeSolver.Order(group.Key)})";
                sp.Color = colors[group.Key]; // Linie und Marker
                sp.LineWidth = 2;
                sp.MarkerSize = 8;
            }
            p.Axes.AutoScale();
            PlotConvergence.Refresh();
        }

        // ------------------------------------------------------------------ Export für den Bericht

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            string dir = FindDocsFolder();
            Directory.CreateDirectory(dir);
            var files = new (WpfPlot Plot, string Name)[]
            {
                (PlotTheta, "theta.png"),
                (PlotVoltage, "spannung_integrator.png"),
                (PlotCurrent, "strom_last.png"),
                (PlotTemperature, "temperatur.png"),
                (PlotConvergence, BenchmarkScenarioBox.SelectedIndex == 0 ? "konvergenz_glatt.png" : "konvergenz_last.png")
            };
            foreach (var (plot, name) in files)
            {
                plot.Plot.SavePng(Path.Combine(dir, name), 1200, 600);
            }
            StatusNote.Text = $"PNGs gespeichert in {dir}";
            StatusNote.Foreground = OkBrush;
        }

        /// <summary>Sucht vom Ausgabeordner aufwärts den Projektordner und liefert dessen docs/-Unterordner.</summary>
        private static string FindDocsFolder()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "SFunctionSimulation.TrackA.csproj")))
                    return Path.Combine(dir.FullName, "docs");
                dir = dir.Parent;
            }
            return Path.Combine(AppContext.BaseDirectory, "docs");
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
