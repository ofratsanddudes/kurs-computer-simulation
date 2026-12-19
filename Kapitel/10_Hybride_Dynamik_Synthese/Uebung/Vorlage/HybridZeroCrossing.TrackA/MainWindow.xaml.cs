using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using HybridZeroCrossing.TrackA.Hybrid;
using HybridZeroCrossing.TrackA.Models;
using HybridZeroCrossing.TrackA.Plc;
using HybridZeroCrossing.TrackA.Simulation;
using ScottPlot.WPF;
using Media = System.Windows.Media;
using Shapes = System.Windows.Shapes;

namespace HybridZeroCrossing.TrackA
{
    /// <summary>
    /// Die Simulation läuft im <see cref="SimulationRunner"/> auf einem eigenen Thread und rechnet der Anzeige etwas voraus.
    /// Pro Bildschirm-Frame wird die Anzeigezeit um die echte Frame-Dauer weitergeschoben und der Zustand genau zu
    /// dieser Zeit aus der Telemetrie interpoliert. Plots bekommen nur die neuen Punkte angehängt.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const double PlotWindow = 3.0;          // angezeigtes Zeitfenster [s]
        private const double PlotInterval = 1.0 / 30.0; // Plots mit 30 Hz neu zeichnen
        private const double Lookahead = 0.06;          // Vorlauf der Simulation gegenüber der Anzeige [s Echtzeit]

        private readonly SimulationRunner _runner;
        private CylinderParameters _params = new();

        private bool _running;
        private double _displayTime;
        private TimeSpan _lastRenderTime = TimeSpan.Zero;
        private double _plotTimer;

        // Angezeigter (interpolierter) Zustand
        private readonly double[] _shown = new double[4];
        private PlcSample _shownPlc;

        // Lesepositionen in der Telemetrie der Simulation
        private int _traceIdx, _plcIdx, _eventIdx, _impactCount;
        private double _lastEnergyRatio;

        // Plot-Puffer (ScottPlot liest sie direkt beim Zeichnen)
        private readonly List<double> _trT = new(), _trX = new(), _trV = new(), _trP1 = new(), _trP2 = new();
        private readonly List<double> _plcT = new(), _plcX = new();
        private readonly List<double> _impT = new(), _impX = new(), _impVm = new(), _impVp = new();

        // Anlage im Canvas
        private readonly Media.SolidColorBrush _chamber1Brush = new();
        private readonly Media.SolidColorBrush _chamber2Brush = new();
        private readonly Shapes.Rectangle _barrel = new() { Stroke = Media.Brushes.Silver, StrokeThickness = 2 };
        private readonly Shapes.Rectangle _capLeft = new() { Fill = Media.Brushes.DimGray };
        private readonly Shapes.Rectangle _capRight = new() { Fill = Media.Brushes.DimGray };
        private readonly Shapes.Rectangle _chamber1 = new();
        private readonly Shapes.Rectangle _chamber2 = new();
        private readonly Shapes.Rectangle _piston = new() { Fill = Media.Brushes.Gainsboro };
        private readonly Shapes.Rectangle _rod = new() { Fill = Media.Brushes.Silver };
        private readonly Shapes.Ellipse _s0Led = new() { Width = 16, Height = 16, Stroke = Media.Brushes.Gray };
        private readonly Shapes.Ellipse _s1Led = new() { Width = 16, Height = 16, Stroke = Media.Brushes.Gray };
        private readonly TextBlock _s0Label = new() { Text = "S0" };
        private readonly TextBlock _s1Label = new() { Text = "S1" };
        private readonly TextBlock _p1Label = new();
        private readonly TextBlock _p2Label = new();

        private double _scale, _inner0, _inner1, _top;
        private const double CanvasLeft = 30, PistonW = 14, CapW = 10, BarrelH = 70;

        public MainWindow()
        {
            InitializeComponent();
            BuildScene();
            SetupPlots();

            _runner = new SimulationRunner(new CylinderSimulation(_params));
            Media.CompositionTarget.Rendering += OnRendering;
            Closed += (s, e) =>
            {
                Media.CompositionTarget.Rendering -= OnRendering;
                _runner.Dispose();
            };
            Loaded += (s, e) => ResetSimulation();
        }

        // ------------------------------------------------------------------ Bedienung

        private void ResetSimulation()
        {
            double factor = PressureBox.SelectedIndex == 1 ? 5.0 : 1.0;
            _params = new CylinderParameters().WithSupplyFactor(factor);
            _runner.Replace(new CylinderSimulation(_params) { ClampSampleTime = ClampCheck.IsChecked == true });
            PlotPhase.Plot.Axes.SetLimits(-20, _params.Stroke * 1000 + 20, -15 * Math.Sqrt(factor), 15 * Math.Sqrt(factor));
            _displayTime = 0.0;
            _traceIdx = _plcIdx = _eventIdx = _impactCount = 0;
            _lastEnergyRatio = 0.0;
            foreach (var list in new[] { _trT, _trX, _trV, _trP1, _trP2, _plcT, _plcX, _impT, _impX, _impVm, _impVp })
                list.Clear();

            Pull();
            Render();
            RefreshPlots();
        }

        private void StartPause_Click(object sender, RoutedEventArgs e)
        {
            _running = !_running;
            StartPauseBtn.Content = _running ? "Pause" : "Start";
        }

        private void Reset_Click(object sender, RoutedEventArgs e) => ResetSimulation();

        /// <summary>Speichert die drei Plots als PNG in den docs-Ordner des Projekts (für das README).</summary>
        private void SavePng_Click(object sender, RoutedEventArgs e)
        {
            RefreshPlots();
            string dir = FindDocsFolder();
            Directory.CreateDirectory(dir);
            PlotPosition.Plot.SavePng(Path.Combine(dir, "ui_position.png"), 1200, 600);
            PlotPressure.Plot.SavePng(Path.Combine(dir, "ui_druecke.png"), 1200, 600);
            PlotPhase.Plot.SavePng(Path.Combine(dir, "ui_phasenportrait.png"), 1200, 600);
            StatusText.Text = "PNGs gespeichert in " + dir;
        }

        /// <summary>Sucht vom Ausgabeordner (bin/...) aufwärts den Projektordner und liefert dessen docs-Unterordner.</summary>
        private static string FindDocsFolder()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "HybridZeroCrossing.TrackA.csproj")))
                    return Path.Combine(dir.FullName, "docs");
                dir = dir.Parent;
            }
            return Path.Combine(AppContext.BaseDirectory, "docs");
        }

        private void PressureBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ResetSimulation(); // neuer Versorgungsdruck -> Simulation neu starten
        }

        private void ClampCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            bool clamp = ClampCheck.IsChecked == true;
            _runner.Write(sim => sim.ClampSampleTime = clamp); // wirkt sofort
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SpeedText != null) SpeedText.Text = $"Zeitlupe: {SpeedSlider.Value:F2}×";
        }

        private void CylinderCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCanvasGeometry();
            RenderScene();
        }

        // ------------------------------------------------------------------ Frame-Schleife

        private void OnRendering(object? sender, EventArgs e)
        {
            TimeSpan now = ((Media.RenderingEventArgs)e).RenderingTime;
            if (now == _lastRenderTime) return; // Rendering feuert u. U. mehrmals pro Frame
            double frameDt = _lastRenderTime == TimeSpan.Zero ? 0.0 : Math.Min((now - _lastRenderTime).TotalSeconds, 0.1);
            _lastRenderTime = now;

            if (_running) _displayTime += frameDt * SpeedSlider.Value;
            _runner.TargetTime = _displayTime + Lookahead * SpeedSlider.Value + 0.01;
            if (!_running) return;

            if (_runner.Error != null)
            {
                _running = false;
                StartPauseBtn.Content = "Start";
                StatusText.Text = "Simulation angehalten: " + _runner.Error;
                return;
            }

            Pull();
            Render();

            _plotTimer += frameDt;
            if (_plotTimer >= PlotInterval)
            {
                _plotTimer = 0.0;
                RefreshPlots();
            }
        }

        /// <summary>
        /// Holt die Telemetrie bis zur Anzeigezeit aus der Simulation (unter dem Lock des Runners)
        /// und interpoliert den Zustand genau zur Anzeigezeit.
        /// </summary>
        private void Pull()
        {
            _runner.Read(sim =>
            {
                if (_displayTime > sim.Time) _displayTime = sim.Time; // nie über die Simulation hinaus anzeigen
                double t = _displayTime;

                var trace = sim.Trace;
                while (_traceIdx < trace.Count && trace[_traceIdx].Time <= t)
                {
                    var p = trace[_traceIdx++];
                    _trT.Add(p.Time); _trX.Add(p.X * 1000); _trV.Add(p.V); _trP1.Add(p.P1 / 1e5); _trP2.Add(p.P2 / 1e5);
                }

                // Lineare Interpolation zwischen dem letzten Punkt <= t und dem nächsten Punkt > t
                var a = trace[Math.Max(0, _traceIdx - 1)];
                var b = _traceIdx < trace.Count ? trace[_traceIdx] : a;
                double w = b.Time > a.Time ? (t - a.Time) / (b.Time - a.Time) : 0.0;
                _shown[0] = a.X + w * (b.X - a.X);
                _shown[1] = a.V + w * (b.V - a.V);
                _shown[2] = a.P1 + w * (b.P1 - a.P1);
                _shown[3] = a.P2 + w * (b.P2 - a.P2);

                var plc = sim.PlcTrace;
                while (_plcIdx < plc.Count && plc[_plcIdx].Time <= t)
                {
                    _shownPlc = plc[_plcIdx++];
                    _plcT.Add(_shownPlc.Time); _plcX.Add(_shownPlc.XZoh * 1000);
                }

                var events = sim.Events;
                while (_eventIdx < events.Count && events[_eventIdx].Time <= t)
                {
                    var ev = events[_eventIdx++];
                    if (ev.Kind != HybridEventKind.Impact) continue;
                    _impactCount++;
                    _lastEnergyRatio = ev.EnergyRatio;
                    _impT.Add(ev.Time);
                    _impX.Add(ev.Location == "rechts" ? _params.Stroke * 1000 : 0.0);
                    _impVm.Add(ev.VelocityBefore);
                    _impVp.Add(ev.VelocityAfter);
                }
                return 0;
            });

            // Punkte vor dem Plotfenster in Blöcken entfernen
            double cutoff = _displayTime - PlotWindow - 0.2;
            Trim(_trT, cutoff, _trX, _trV, _trP1, _trP2);
            Trim(_plcT, cutoff, _plcX);
            Trim(_impT, cutoff, _impX, _impVm, _impVp);
        }

        private static void Trim(List<double> time, double cutoff, params List<double>[] others)
        {
            int n = 0;
            while (n < time.Count && time[n] < cutoff) n++;
            if (n < 200 && (n == 0 || n < time.Count / 4)) return;
            time.RemoveRange(0, n);
            foreach (var list in others) list.RemoveRange(0, n);
        }

        // ------------------------------------------------------------------ Anzeige

        private void BuildScene()
        {
            _chamber1.Fill = _chamber1Brush;
            _chamber2.Fill = _chamber2Brush;
            foreach (UIElement el in new UIElement[]
                     { _chamber1, _chamber2, _barrel, _capLeft, _capRight, _rod, _piston, _s0Led, _s1Led, _s0Label, _s1Label, _p1Label, _p2Label })
            {
                CylinderCanvas.Children.Add(el);
            }
        }

        private void UpdateCanvasGeometry()
        {
            double w = CylinderCanvas.ActualWidth, h = CylinderCanvas.ActualHeight;
            if (w < 200 || h < 150) return;

            _scale = (w - CanvasLeft - 2 * CapW - PistonW - 40) / (2.0 * _params.Stroke); // px pro m
            _inner0 = CanvasLeft + CapW;                             // Anschlag x = 0
            _inner1 = _inner0 + PistonW + _params.Stroke * _scale;   // Anschlag x = L
            _top = h * 0.45 - BarrelH / 2;

            Place(_capLeft, CanvasLeft, _top - 6, CapW, BarrelH + 12);
            Place(_capRight, _inner1, _top - 6, CapW, BarrelH + 12);
            Place(_barrel, _inner0, _top, _inner1 - _inner0, BarrelH);

            double s0x = _inner0 + PistonW / 2, s1x = s0x + _params.Stroke * _scale;
            Place(_s0Led, s0x - 8, _top - 32, 16, 16);
            Place(_s1Led, s1x - 8, _top - 32, 16, 16);
            SetPos(_s0Label, s0x - 7, _top - 52);
            SetPos(_s1Label, s1x - 7, _top - 52);
            SetPos(_p1Label, _inner0 + 4, _top + BarrelH + 10);
            SetPos(_p2Label, _inner1 - 85, _top + BarrelH + 10);
        }

        private void Render()
        {
            RenderScene();

            StepText.Text = "SPS-Schritt: " + (_shownPlc.Step switch
            {
                PlcStep.Grundstellung => "0 Grundstellung",
                PlcStep.VerweilenHinten => "1 Verweilen hinten (200 ms)",
                PlcStep.Ausfahren => "2 Ausfahren",
                PlcStep.VerweilenVorne => "3 Verweilen vorne (200 ms)",
                _ => "4 Einfahren"
            });
            PlcText.Text = $"S0 = {(_shownPlc.S0 ? 1 : 0)}   S1 = {(_shownPlc.S1 ? 1 : 0)}   Ventil: {_shownPlc.Valve}";

            var ci = CultureInfo.InvariantCulture;
            var (overshoot, sampleErr) = _runner.Read(sim => (sim.MaxOvershoot, sim.MaxSampleTimeError));
            StatusText.Text = string.Format(ci,
                "t = {0:F3} s   x = {1:F1} mm   v = {2:F2} m/s   p1 = {3:F2} bar   p2 = {4:F2} bar   " +
                "Stöße: {5}   E+/E-: {6:F4} (Soll e² = {7:F2})   max. Überschreitung: {8:F4} mm   Taktfehler: {9:F3} ms",
                _displayTime, _shown[0] * 1000, _shown[1], _shown[2] / 1e5, _shown[3] / 1e5,
                _impactCount, _lastEnergyRatio, _params.Restitution * _params.Restitution, overshoot * 1000, sampleErr * 1000);
        }

        private void RenderScene()
        {
            if (_scale <= 0) return;

            double pistonX = _inner0 + _shown[0] * _scale;
            Place(_piston, pistonX, _top + 2, PistonW, BarrelH - 4);
            Place(_chamber1, _inner0, _top + 2, pistonX - _inner0, BarrelH - 4);
            Place(_chamber2, pistonX + PistonW, _top + 2, _inner1 - pistonX - PistonW, BarrelH - 4);
            _chamber1Brush.Color = PressureColor(_shown[2]);
            _chamber2Brush.Color = PressureColor(_shown[3]);
            Place(_rod, pistonX + PistonW, _top + BarrelH / 2 - 6, _params.Stroke * _scale + CapW + 20, 12);

            // Endschalter so, wie die SPS sie im letzten Takt gelesen hat (ZOH)
            _s0Led.Fill = _shownPlc.S0 ? Media.Brushes.LimeGreen : Media.Brushes.DimGray;
            _s1Led.Fill = _shownPlc.S1 ? Media.Brushes.LimeGreen : Media.Brushes.DimGray;
            _p1Label.Text = $"p1 = {_shown[2] / 1e5:F2} bar";
            _p2Label.Text = $"p2 = {_shown[3] / 1e5:F2} bar";
        }

        private static void Place(FrameworkElement el, double x, double y, double width, double height)
        {
            el.Width = Math.Max(0, width);
            el.Height = Math.Max(0, height);
            Canvas.SetLeft(el, x);
            Canvas.SetTop(el, y);
        }

        private static void SetPos(UIElement el, double x, double y)
        {
            Canvas.SetLeft(el, x);
            Canvas.SetTop(el, y);
        }

        /// <summary>Kammerfarbe: dunkel bei Umgebungsdruck, hellblau bei Versorgungsdruck.</summary>
        private Media.Color PressureColor(double pressure)
        {
            double f = Math.Clamp((pressure - _params.AmbientPressure) / (_params.SupplyPressure - _params.AmbientPressure), 0.0, 1.0);
            return Media.Color.FromRgb((byte)(0x2A + f * 0x25), (byte)(0x33 + f * 0x70), (byte)(0x45 + f * 0xBA));
        }

        // ------------------------------------------------------------------ Plots (ScottPlot 5)

        private void SetupPlots()
        {
            foreach (var plot in new[] { PlotPosition.Plot, PlotPressure.Plot, PlotPhase.Plot })
                ApplyDarkTheme(plot);

            var pp = PlotPosition.Plot;
            pp.Title("Kolbenposition: kontinuierlich vs. SPS-Abtastung (ZOH)");
            pp.XLabel("t [s]");
            pp.YLabel("x [mm]");
            AddLine(pp, _trT, _trX, ScottPlot.Colors.DodgerBlue, "x(t)");
            AddLine(pp, _plcT, _plcX, ScottPlot.Colors.LimeGreen, "x_ZOH (10 ms)");
            pp.ShowLegend();

            var pr = PlotPressure.Plot;
            pr.Title("Kammerdrücke");
            pr.XLabel("t [s]");
            pr.YLabel("p [bar]");
            AddLine(pr, _trT, _trP1, ScottPlot.Colors.Crimson, "p1");
            AddLine(pr, _trT, _trP2, ScottPlot.Colors.Turquoise, "p2");
            pr.ShowLegend();

            var ph = PlotPhase.Plot;
            ph.Title("Phasenportrait (x, v)");
            ph.XLabel("x [mm]");
            ph.YLabel("v [m/s]");
            AddLine(ph, _trX, _trV, ScottPlot.Colors.DodgerBlue, "Trajektorie");
            var before = ph.Add.ScatterPoints(_impX, _impVm);
            before.Color = ScottPlot.Colors.Orange;
            before.LegendText = "v⁻ vor dem Stoß";
            var after = ph.Add.ScatterPoints(_impX, _impVp);
            after.Color = ScottPlot.Colors.Turquoise;
            after.LegendText = "v⁺ = −e·v⁻";
            ph.ShowLegend();
        }

        private void RefreshPlots()
        {
            double tEnd = Math.Max(_displayTime, PlotWindow);
            PlotPosition.Plot.Axes.SetLimits(tEnd - PlotWindow, tEnd, -20, _params.Stroke * 1000 + 20);
            PlotPressure.Plot.Axes.SetLimits(tEnd - PlotWindow, tEnd, 0, _params.SupplyPressure / 1e5 + 0.5);
            PlotPosition.Refresh();
            PlotPressure.Refresh();
            PlotPhase.Refresh();
        }

        /// <summary>Dark Mode für ScottPlot.</summary>
        private static void ApplyDarkTheme(ScottPlot.Plot plot)
        {
            plot.FigureBackground.Color = ScottPlot.Color.FromHex("#252526");
            plot.DataBackground.Color = ScottPlot.Color.FromHex("#1E1E1E");
            plot.Axes.Color(ScottPlot.Color.FromHex("#D7D7D7"));
            plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#3A3A3A");
            plot.Legend.BackgroundColor = ScottPlot.Color.FromHex("#2D2D2D");
            plot.Legend.FontColor = ScottPlot.Color.FromHex("#E0E0E0");
            plot.Legend.OutlineColor = ScottPlot.Color.FromHex("#4A4A4A");
        }

        private static void AddLine(ScottPlot.Plot plot, List<double> x, List<double> y, ScottPlot.Color color, string legend)
        {
            var sp = plot.Add.ScatterLine(x, y);
            sp.LegendText = legend;
            sp.Color = color;
            sp.LineWidth = 2;
        }
    }
}
