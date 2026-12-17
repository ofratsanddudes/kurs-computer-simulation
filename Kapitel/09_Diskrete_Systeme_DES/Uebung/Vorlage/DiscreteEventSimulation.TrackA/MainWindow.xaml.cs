using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using DiscreteEventSimulation.TrackA.Analysis;
using DiscreteEventSimulation.TrackA.Models;
using DiscreteEventSimulation.TrackA.Simulation;
using ScottPlot;
using ScottPlot.WPF;

namespace DiscreteEventSimulation.TrackA
{
    public partial class MainWindow : Window
    {
        // Farben für den dunklen Hintergrund (wie Termin 08)
        private static readonly ScottPlot.Color CBlue = ScottPlot.Color.FromHex("#4FA3FF");
        private static readonly ScottPlot.Color CRed = ScottPlot.Color.FromHex("#FF6B6B");
        private static readonly ScottPlot.Color COrange = ScottPlot.Color.FromHex("#FFB454");
        private static readonly ScottPlot.Color CTeal = ScottPlot.Color.FromHex("#2EC4B6");
        private static readonly ScottPlot.Color CGray = ScottPlot.Color.FromHex("#9E9E9E");
        private static readonly ScottPlot.Color CYellow = ScottPlot.Color.FromHex("#E5C07B");

        private static readonly SolidColorBrush OkBrush = new(System.Windows.Media.Color.FromRgb(0x4E, 0xC9, 0xB0));
        private static readonly SolidColorBrush ErrorBrush = new(System.Windows.Media.Color.FromRgb(0xFF, 0x6B, 0x6B));

        public MainWindow()
        {
            InitializeComponent();

            // Theme und Legende nur einmal setzen: ShowLegend(Edge) fügt bei jedem Aufruf ein neues Panel hinzu.
            foreach (var plot in AllPlots().Select(p => p.Plot))
            {
                ApplyDarkTheme(plot);
                plot.ShowLegend(Edge.Right);
            }

            Loaded += async (s, e) =>
            {
                await RunSingleAsync();
                await RunMonteCarloAsync();
            };
        }

        private IEnumerable<WpfPlot> AllPlots() => new[] { PlotHistogram, PlotMonteCarlo, PlotTrace };

        // ------------------------------------------------------------------ Eingaben

        private static double ParseOr(string text, double fallback)
        {
            text = text.Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
        }

        private PaintShopConfig ReadConfig() => new()
        {
            ArrivalRate = Math.Max(1e-3, ParseOr(LambdaBox.Text, 4.0)),
            ServiceRate = Math.Max(1e-3, ParseOr(MuBox.Text, 1.5)),
            Cabins = Math.Max(1, (int)ParseOr(CabinsBox.Text, 3)),
            BufferCapacity = Math.Max(0, (int)ParseOr(BufferBox.Text, 25)),
            ExpressShare = Math.Clamp(ParseOr(ExpressBox.Text, 20) / 100.0, 0.0, 1.0),
            Duration = Math.Max(10.0, ParseOr(DurationBox.Text, 50_000)),
            TraceUntil = Math.Max(0.0, ParseOr(TraceBox.Text, 300))
        };

        // ------------------------------------------------------------------ Einzellauf (A.1 – A.3)

        private async void RunSingle_Click(object sender, RoutedEventArgs e) => await RunSingleAsync();

        private async Task RunSingleAsync()
        {
            PaintShopConfig cfg;
            try
            {
                cfg = ReadConfig();
                cfg.Validate();
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
                return;
            }

            RunButton.IsEnabled = false;
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var result = await Task.Run(() => PaintShopSimulation.Run(cfg, seed: 42));   // UI bleibt bedienbar
                sw.Stop();

                KpiGrid.ItemsSource = KpiTable.Build(result);
                LittleText.Text = KpiTable.LittleProof(result);
                DrawHistogram(result);
                DrawTrace(result);

                RhoText.Text = $"ρ = λ/(c·μ) = {cfg.Utilization:F3}";
                BlockText.Text = $"P_Block = {result.Total.BlockingProbability * 100:F3} %   λ_eff = {result.Total.EffectiveArrivalRate:F4} /h";
                EventsText.Text = $"Ereignisse: {result.EventsProcessed:N0}";
                StatusNote.Text = $"{cfg.Duration:N0} h simuliert in {sw.ElapsedMilliseconds} ms (Seed 42)";
                StatusNote.Foreground = OkBrush;
            }
            finally
            {
                RunButton.IsEnabled = true;
            }
        }

        // ------------------------------------------------------------------ Monte-Carlo (A.4)

        private async void RunMonteCarlo_Click(object sender, RoutedEventArgs e) => await RunMonteCarloAsync();

        private async Task RunMonteCarloAsync()
        {
            PaintShopConfig cfg;
            int replications;
            try
            {
                double warmUp = Math.Max(0.0, ParseOr(WarmUpBox.Text, 0));
                double runLength = Math.Max(10.0, ParseOr(RunDurationBox.Text, 5000));
                replications = Math.Max(2, (int)ParseOr(ReplicationsBox.Text, 100));
                cfg = ReadConfig() with { Duration = warmUp + runLength, WarmUp = warmUp };
                cfg.Validate();
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
                return;
            }

            MonteCarloButton.IsEnabled = false;
            MonteCarloButton.Content = "rechnet …";
            try
            {
                var mc = await Task.Run(() => MonteCarlo.Run(cfg, replications));
                MonteCarloText.Text = KpiTable.MonteCarloSummary(mc, cfg, replications);
                DrawMonteCarlo(mc, cfg);
                StatusNote.Text = $"Monte-Carlo: {replications} Replikationen in {mc.ElapsedMs:F0} ms";
                StatusNote.Foreground = OkBrush;
            }
            finally
            {
                MonteCarloButton.IsEnabled = true;
                MonteCarloButton.Content = "Monte-Carlo (Parallel.For)";
            }
        }

        private void ShowError(string message)
        {
            StatusNote.Text = "Eingabe ungültig: " + message;
            StatusNote.Foreground = ErrorBrush;
        }

        // ------------------------------------------------------------------ Plots

        private static void Prepare(WpfPlot wpf, string title, string xLabel, string yLabel)
        {
            var plot = wpf.Plot;
            plot.Clear();
            plot.Title(title);
            plot.Axes.Bottom.Label.Text = xLabel;
            plot.Axes.Left.Label.Text = yLabel;
        }

        private static ScottPlot.Plottables.Scatter AddLine(Plot plot, double[] x, double[] y, ScottPlot.Color color,
            string legend, float width = 2f, LinePattern? pattern = null)
        {
            var sp = plot.Add.Scatter(x, y);
            sp.LegendText = legend;
            sp.LineColor = color;
            sp.LineWidth = width;
            sp.MarkerSize = 0;
            if (pattern.HasValue) sp.LinePattern = pattern.Value;
            return sp;
        }

        private static ScottPlot.Plottables.HorizontalLine AddHLine(Plot plot, double y, ScottPlot.Color color, string legend,
            LinePattern pattern, float width = 1.5f)
        {
            var line = plot.Add.HorizontalLine(y);
            line.Color = color;
            line.LineWidth = width;
            line.LinePattern = pattern;
            line.LegendText = legend;
            return line;
        }

        private void DrawHistogram(PaintShopResult r)
        {
            // Verweilzeiten W = t_out − t_in getrennt nach Klasse, als relative Häufigkeit (Express hat nur 20 % der Aufträge)
            Prepare(PlotHistogram, "Verteilung der Verweilzeiten W = t_out − t_in (Einzellauf)", "Verweilzeit W [h]", "Anteil der Karosserien [%]");
            var p = PlotHistogram.Plot;

            var wExpress = r.Bodies.Where(b => b.Class == OrderClass.Express).Select(b => b.SystemTime).ToList();
            var wStandard = r.Bodies.Where(b => b.Class == OrderClass.Standard).Select(b => b.SystemTime).ToList();
            if (wExpress.Count + wStandard.Count < 10)
            {
                PlotHistogram.Refresh();
                return;
            }

            const int bins = 40;
            double maxW = Math.Max(0.1, PlotData.Quantile(r.Bodies.Select(b => b.SystemTime), 0.995));
            double width = maxW / bins;
            var (centers, pctE) = PlotData.Histogram(wExpress, maxW, bins);
            var (_, pctS) = PlotData.Histogram(wStandard, maxW, bins);

            // Zwei Balken je Klasse nebeneinander
            var barsE = p.Add.Bars(centers.Select(x => x - 0.22 * width).ToArray(), pctE);
            foreach (var bar in barsE.Bars)
            {
                bar.Size = width * 0.42;
                bar.FillColor = CYellow;
            }
            var barsS = p.Add.Bars(centers.Select(x => x + 0.22 * width).ToArray(), pctS);
            foreach (var bar in barsS.Bars)
            {
                bar.Size = width * 0.42;
                bar.FillColor = CBlue;
            }

            // Mittelwerte als senkrechte Linien (tragen auch die Legende)
            var vE = p.Add.VerticalLine(r.Express.MeanSystemTime);
            vE.Color = CYellow;
            vE.LineWidth = 2;
            vE.LinePattern = LinePattern.Dashed;
            vE.LegendText = $"Express (Prio 0): W̄ = {r.Express.MeanSystemTime:F3} h";

            var vS = p.Add.VerticalLine(r.Standard.MeanSystemTime);
            vS.Color = CBlue;
            vS.LineWidth = 2;
            vS.LinePattern = LinePattern.Dashed;
            vS.LegendText = $"Standard (Prio 1): W̄ = {r.Standard.MeanSystemTime:F3} h";

            var vT = p.Add.VerticalLine(r.Total.MeanSystemTime);
            vT.Color = CRed;
            vT.LineWidth = 2;
            vT.LegendText = $"Gesamt: W̄ = {r.Total.MeanSystemTime:F3} h";

            p.Axes.AutoScale();
            p.Axes.SetLimitsX(0, maxW);
            PlotHistogram.Refresh();
        }

        private void DrawMonteCarlo(MonteCarloResult mc, PaintShopConfig cfg)
        {
            Prepare(PlotMonteCarlo, $"Monte-Carlo: {mc.MeanW.Length} Replikationen (Parallel.For) & 95%-Konfidenzintervall",
                "Replikation r", "mittlere Verweilzeit W̄_r [h]");
            var p = PlotMonteCarlo.Plot;
            var ci = mc.W;
            double wAna = MmckAnalytics.Compute(cfg.ArrivalRate, cfg.ServiceRate, cfg.Cabins, cfg.BufferCapacity).MeanSystemTime;

            double[] runs = Enumerable.Range(1, mc.MeanW.Length).Select(i => (double)i).ToArray();
            var sp = p.Add.Scatter(runs, mc.MeanW);
            sp.LegendText = "W̄_r je Replikation";
            sp.Color = CTeal;
            sp.LineWidth = 0;
            sp.MarkerSize = 6;

            AddHLine(p, ci.Mean, CYellow, $"Mittelwert W̄ = {ci.Mean:F4} h", LinePattern.Solid, 2f);
            AddHLine(p, ci.Upper, COrange, $"95%-CI: ± {ci.HalfWidth:F4} h", LinePattern.Dashed);
            AddHLine(p, ci.Lower, COrange, "", LinePattern.Dashed);
            AddHLine(p, wAna, CGray, $"analytisch M/M/{cfg.Cabins}/{cfg.BufferCapacity}: {wAna:F4} h", LinePattern.Dotted, 2f);

            p.Axes.AutoScale();
            PlotMonteCarlo.Refresh();
        }

        private void DrawTrace(PaintShopResult r)
        {
            Prepare(PlotTrace, $"Puffer- und Kabinenbelegung über die ersten {r.Config.TraceUntil:F0} h", "Zeit [h]", "Anzahl Karosserien");
            var p = PlotTrace.Plot;
            if (r.Trace.Count == 0)
            {
                PlotTrace.Refresh();
                return;
            }

            var times = r.Trace.Select(tp => tp.Time).ToList();
            double tEnd = Math.Min(r.Config.TraceUntil, r.Config.Duration);
            var (xq, yq) = PlotData.Steps(times, r.Trace.Select(tp => (double)tp.InQueue).ToList(), tEnd);
            var (xb, yb) = PlotData.Steps(times, r.Trace.Select(tp => (double)tp.BusyCabins).ToList(), tEnd);

            AddHLine(p, r.Config.BufferCapacity, CRed, $"Puffergrenze K = {r.Config.BufferCapacity}", LinePattern.Dashed);
            AddLine(p, xb, yb, CTeal, "belegte Kabinen", 1.5f);
            AddLine(p, xq, yq, CBlue, "wartende Karosserien L_q(t)", 1.8f);

            p.Axes.AutoScale();
            p.Axes.SetLimitsY(-0.5, r.Config.BufferCapacity + 2);
            PlotTrace.Refresh();
        }

        // ------------------------------------------------------------------ Export für den Bericht

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            string dir = FindDocsFolder();
            Directory.CreateDirectory(dir);
            var files = new (WpfPlot Plot, string Name)[]
            {
                (PlotHistogram, "verweilzeiten.png"),
                (PlotMonteCarlo, "montecarlo.png"),
                (PlotTrace, "pufferverlauf.png")
            };
            foreach (var (plot, name) in files)
                plot.Plot.SavePng(Path.Combine(dir, name), 1200, 600);

            StatusNote.Text = $"PNGs gespeichert in {dir}";
            StatusNote.Foreground = OkBrush;
        }

        /// <summary>Sucht vom Ausgabeordner aufwärts den Projektordner und liefert dessen docs/-Unterordner.</summary>
        private static string FindDocsFolder()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "DiscreteEventSimulation.TrackA.csproj")))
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
