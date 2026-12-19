using System.Collections.ObjectModel;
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
    /// <summary>Eine Zeile im Event-Protokoll (nur Anzeige).</summary>
    public sealed record EventRow(string Zeit, string Art, string Ort, string VMinus, string VPlus,
        string Verhaeltnis, string Residuum, string Grund);

    /// <summary>
    /// Oberfläche: Die Simulation läuft im <see cref="SimulationRunner"/> auf einem eigenen Thread und rechnet der
    /// Anzeige etwas voraus. Pro Bildschirm-Frame (CompositionTarget.Rendering) wird die Anzeigezeit um die echte
    /// Frame-Dauer × Zeitlupe weitergeschoben, der Zustand genau zu dieser Zeit aus der Telemetrie interpoliert und
    /// gezeichnet. Plots bekommen nur die neuen Punkte angehängt und werden gedrosselt neu gezeichnet.
    /// </summary>
    public partial class MainWindow : Window
    {
        // Farben für den dunklen Hintergrund (wie Termin 08/09)
        private static readonly ScottPlot.Color CBlue = ScottPlot.Color.FromHex("#4FA3FF");
        private static readonly ScottPlot.Color CRed = ScottPlot.Color.FromHex("#FF6B6B");
        private static readonly ScottPlot.Color COrange = ScottPlot.Color.FromHex("#FFB454");
        private static readonly ScottPlot.Color CTeal = ScottPlot.Color.FromHex("#2EC4B6");
        private static readonly ScottPlot.Color CGreen = ScottPlot.Color.FromHex("#6BCB77");
        private static readonly ScottPlot.Color CGray = ScottPlot.Color.FromHex("#9E9E9E");

        private static readonly Media.SolidColorBrush LedOff = Frozen(0x3C, 0x3C, 0x3C);
        private static readonly Media.SolidColorBrush LedOn = Frozen(0x6B, 0xCB, 0x77);
        private static readonly Media.SolidColorBrush StepActive = Frozen(0x0D, 0x6E, 0xFD);
        private static readonly Media.SolidColorBrush StepIdle = Frozen(0x2D, 0x2D, 0x2D);
        private static readonly Media.SolidColorBrush OkBrush = Frozen(0x4E, 0xC9, 0xB0);
        private static readonly Media.SolidColorBrush ErrorBrush = Frozen(0xFF, 0x6B, 0x6B);

        private const double PlotWindow = 3.0;          // angezeigtes Zeitfenster [s Simulationszeit]
        private const double PlotInterval = 1.0 / 30.0; // Plots mit 30 Hz neu zeichnen [s Echtzeit]
        private const double StatusInterval = 0.1;      // Statuszeile mit 10 Hz [s Echtzeit]
        private const int MaxEventRows = 300;

        private readonly SimulationRunner _runner;
        private CylinderParameters _params = new();
        private double _solverStep = 0.003;

        // Anzeige-Zeitachse
        private bool _running;
        private double _displayTime;
        private TimeSpan _lastRenderTime = TimeSpan.Zero;
        private double _plotTimer, _statusTimer;

        // Angezeigter (interpolierter) Zustand
        private double[] _shown = new double[4];
        private PistonMode _shownMode = PistonMode.AtStopLeft;
        private PlcSample _shownPlc;

        // Lesepositionen in der Telemetrie der Simulation
        private int _traceIdx, _plcIdx, _eventIdx, _switchIdx;
        private int _impactCount;
        private readonly List<double> _cycleStarts = new();

        // Plot-Puffer (gehören der UI, ScottPlot liest sie direkt beim Zeichnen)
        private readonly List<double> _trT = new(), _trX = new(), _trV = new(), _trP1 = new(), _trP2 = new();
        private readonly List<double> _plcT = new(), _plcX = new();
        private readonly List<double> _impT = new(), _impX = new(), _impVm = new(), _impVp = new();

        private readonly ObservableCollection<EventRow> _eventRows = new();

        // Anlagen-Grafik (einmal erzeugt, pro Frame nur verschoben)
        private readonly Media.SolidColorBrush _chamber1Brush = new();
        private readonly Media.SolidColorBrush _chamber2Brush = new();
        private readonly Shapes.Rectangle _barrel = new() { Stroke = Media.Brushes.Silver, StrokeThickness = 2 };
        private readonly Shapes.Rectangle _capLeft = new() { Fill = Media.Brushes.DimGray };
        private readonly Shapes.Rectangle _capRight = new() { Fill = Media.Brushes.DimGray };
        private readonly Shapes.Rectangle _chamber1 = new();
        private readonly Shapes.Rectangle _chamber2 = new();
        private readonly Shapes.Rectangle _piston = new() { Fill = Media.Brushes.Gainsboro, Stroke = Media.Brushes.Black, StrokeThickness = 1 };
        private readonly Shapes.Rectangle _rod = new() { Fill = Media.Brushes.Silver };
        private readonly Shapes.Rectangle _plate = new() { Fill = Frozen(0xFF, 0xB4, 0x54) };
        private readonly Shapes.Ellipse _s0Visual = new() { Width = 16, Height = 16, Stroke = Media.Brushes.Gray, StrokeThickness = 1 };
        private readonly Shapes.Ellipse _s1Visual = new() { Width = 16, Height = 16, Stroke = Media.Brushes.Gray, StrokeThickness = 1 };
        private readonly TextBlock _p1Label = new() { FontSize = 12 };
        private readonly TextBlock _p2Label = new() { FontSize = 12 };
        private readonly TextBlock _s0Label = new() { Text = "S0", FontSize = 11 };
        private readonly TextBlock _s1Label = new() { Text = "S1", FontSize = 11 };
        private readonly TextBlock _valveLabel = new() { FontSize = 13, FontWeight = FontWeights.SemiBold };
        private readonly TextBlock _modeLabel = new() { FontSize = 13 };

        // Geometrie des Canvas (nur bei Größenänderung neu berechnet)
        private double _scale, _inner0, _inner1, _top;
        private const double CanvasLeft = 40, PistonW = 16, CapW = 12, BarrelH = 80;

        public MainWindow()
        {
            InitializeComponent();
            BuildScene();
            SetupPlots();
            EventGrid.ItemsSource = _eventRows;

            _runner = new SimulationRunner(new CylinderSimulation(_params, _solverStep));
            Media.CompositionTarget.Rendering += OnRendering;
            Closed += (s, e) =>
            {
                Media.CompositionTarget.Rendering -= OnRendering;
                _runner.Dispose();
            };
            Loaded += (s, e) => ResetSimulation();
        }

        private static Media.SolidColorBrush Frozen(byte r, byte g, byte b)
        {
            var brush = new Media.SolidColorBrush(Media.Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private WpfPlot[] AllPlots() => new[] { PlotPosition, PlotPressure, PlotPhase };

        // ------------------------------------------------------------------ Bedienung

        private void ResetSimulation()
        {
            double factor = PressureBox.SelectedIndex switch { 1 => 2.0, 2 => 5.0, _ => 1.0 };
            _solverStep = StepBox.SelectedIndex switch { 0 => 0.001, 2 => 0.007, _ => 0.003 };
            _params = new CylinderParameters().WithSupplyFactor(factor);

            var sim = new CylinderSimulation(_params, solverStep: _solverStep, plcPeriod: 0.01)
            {
                ClampSampleTime = ClampCheck.IsChecked == true
            };
            _runner.Replace(sim);

            _displayTime = 0.0;
            _traceIdx = _plcIdx = _eventIdx = _switchIdx = 0;
            _impactCount = 0;
            _cycleStarts.Clear();
            foreach (var list in new[] { _trT, _trX, _trV, _trP1, _trP2, _plcT, _plcX, _impT, _impX, _impVm, _impVp })
                list.Clear();
            _eventRows.Clear();

            PlotPhase.Plot.Axes.SetLimits(-20, _params.Stroke * 1000 + 20, -15 * Math.Sqrt(factor), 15 * Math.Sqrt(factor));
            UpdateCanvasGeometry();

            StatusNote.Text = $"Reset: p0 = {_params.SupplyPressure / 1e5:F0} bar, dt = {_solverStep * 1000:F0} ms, T_SPS = 10 ms, " +
                              $"Takt-Klemmung {(sim.ClampSampleTime ? "ein" : "aus")}.";
            StatusNote.Foreground = (Media.Brush)FindResource("TextMuted");

            Pull();
            RenderScene();
            RenderPlc();
            RenderStatus();
            RefreshPlots(all: true);
        }

        private void StartPause_Click(object sender, RoutedEventArgs e)
        {
            _running = !_running;
            StartPauseBtn.Content = _running ? "Pause" : "Start";
        }

        private void Reset_Click(object sender, RoutedEventArgs e) => ResetSimulation();

        private void ClampCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            bool clamp = ClampCheck.IsChecked == true;
            _runner.Write(sim => sim.ClampSampleTime = clamp); // wirkt sofort, Taktfehler-Maximum bleibt sichtbar
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (SpeedCaption != null)
                SpeedCaption.Text = $"Zeitlupe: {SpeedSlider.Value:F2} × Echtzeit";
        }

        private void PlotTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // SelectionChanged der DataGrid-Zeilen blubbert auch hierher -> nur Tabwechsel beachten
            if (e.OriginalSource == PlotTabs && IsLoaded) RefreshPlots(all: false);
        }

        private void CylinderCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCanvasGeometry();
            RenderScene();
        }

        // ------------------------------------------------------------------ Frame-Schleife

        private void OnRendering(object? sender, EventArgs e)
        {
            // Rendering feuert u. U. mehrmals pro Frame -> nur bei neuem Frame-Zeitstempel arbeiten
            TimeSpan now = ((Media.RenderingEventArgs)e).RenderingTime;
            if (now == _lastRenderTime) return;
            double frameDt = _lastRenderTime == TimeSpan.Zero ? 0.0 : Math.Min((now - _lastRenderTime).TotalSeconds, 0.1);
            _lastRenderTime = now;

            if (_running)
            {
                _displayTime += frameDt * SpeedSlider.Value;
            }

            // Vorlauf für den Simulations-Thread: ~50 ms Echtzeit plus zwei Solver-Schritte
            _runner.TargetTime = _displayTime + 0.05 * SpeedSlider.Value + 2 * _solverStep;

            if (_running)
            {
                Pull();
                RenderScene();
                RenderPlc();
            }

            if (_runner.Error != null && _running)
            {
                _running = false;
                StartPauseBtn.Content = "Start";
                StatusNote.Text = "Simulation angehalten: " + _runner.Error;
                StatusNote.Foreground = ErrorBrush;
            }

            _plotTimer += frameDt;
            if (_running && _plotTimer >= PlotInterval)
            {
                _plotTimer = 0.0;
                RefreshPlots(all: false);
            }

            _statusTimer += frameDt;
            if (_running && _statusTimer >= StatusInterval)
            {
                _statusTimer = 0.0;
                RenderStatus();
            }
        }

        /// <summary>
        /// Holt alle Telemetrie bis zur Anzeigezeit aus der Simulation (unter dem Lock des Runners) und interpoliert
        /// den Zustand genau zur Anzeigezeit. Neue Punkte werden an die Plot-Puffer angehängt.
        /// </summary>
        private void Pull()
        {
            _runner.Read(sim =>
            {
                // Hinkt die Simulation hinterher (sehr langsamer Rechner), wartet die Anzeige statt zu extrapolieren
                if (_displayTime > sim.Time) _displayTime = sim.Time;
                double t = _displayTime;

                var trace = sim.Trace;
                while (_traceIdx < trace.Count && trace[_traceIdx].Time <= t)
                {
                    var p = trace[_traceIdx++];
                    _trT.Add(p.Time); _trX.Add(p.X * 1000); _trV.Add(p.V); _trP1.Add(p.P1 / 1e5); _trP2.Add(p.P2 / 1e5);
                }

                // Lineare Interpolation zwischen dem letzten Punkt <= t und dem nächsten Punkt > t
                var a = trace[Math.Max(0, _traceIdx - 1)];
                if (_traceIdx < trace.Count)
                {
                    var b = trace[_traceIdx];
                    double w = b.Time > a.Time ? (t - a.Time) / (b.Time - a.Time) : 0.0;
                    _shown[0] = a.X + w * (b.X - a.X);
                    _shown[1] = a.V + w * (b.V - a.V);
                    _shown[2] = a.P1 + w * (b.P1 - a.P1);
                    _shown[3] = a.P2 + w * (b.P2 - a.P2);
                }
                else
                {
                    _shown[0] = a.X; _shown[1] = a.V; _shown[2] = a.P1; _shown[3] = a.P2;
                }
                _shownMode = a.Mode;

                var plc = sim.PlcTrace;
                while (_plcIdx < plc.Count && plc[_plcIdx].Time <= t)
                {
                    var s = plc[_plcIdx++];
                    _plcT.Add(s.Time); _plcX.Add(s.XZoh * 1000);
                    _shownPlc = s;
                }

                var events = sim.Events;
                while (_eventIdx < events.Count && events[_eventIdx].Time <= t)
                {
                    var ev = events[_eventIdx++];
                    AddEventRow(ev);
                    if (ev.Kind == HybridEventKind.Impact)
                    {
                        _impactCount++;
                        _impT.Add(ev.Time);
                        _impX.Add(ev.Location == "rechts" ? _params.Stroke * 1000 : 0.0);
                        _impVm.Add(ev.VelocityBefore);
                        _impVp.Add(ev.VelocityAfter);
                    }
                }

                var switches = sim.ValveSwitches;
                while (_switchIdx < switches.Count && switches[_switchIdx].Time <= t)
                {
                    var sw = switches[_switchIdx++];
                    if (sw.Valve == ValvePosition.Ausfahren) _cycleStarts.Add(sw.Time);
                }
                return 0;
            });

            TrimBuffers();
        }

        /// <summary>Wirft Punkte vor dem Plotfenster weg, in Blöcken, damit RemoveRange selten läuft.</summary>
        private void TrimBuffers()
        {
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

        private void AddEventRow(HybridEvent ev)
        {
            var ci = CultureInfo.InvariantCulture;
            _eventRows.Insert(0, new EventRow(
                ev.Time.ToString("F5", ci),
                ev.Kind.ToString(),
                ev.Location,
                ev.VelocityBefore.ToString("F4", ci),
                ev.VelocityAfter.ToString("F4", ci),
                ev.Kind == HybridEventKind.Impact ? ev.EnergyRatio.ToString("F6", ci) : "–",
                ev.Residual.ToString("E1", ci),
                ev.Reason));
            if (_eventRows.Count > MaxEventRows) _eventRows.RemoveAt(_eventRows.Count - 1);
        }

        // ------------------------------------------------------------------ Anlage im Canvas

        private void BuildScene()
        {
            _chamber1.Fill = _chamber1Brush;
            _chamber2.Fill = _chamber2Brush;
            foreach (UIElement el in new UIElement[]
                     { _chamber1, _chamber2, _barrel, _capLeft, _capRight, _rod, _piston, _plate,
                       _s0Visual, _s1Visual, _s0Label, _s1Label, _p1Label, _p2Label, _valveLabel, _modeLabel })
            {
                CylinderCanvas.Children.Add(el);
            }
        }

        /// <summary>Statische Teile (Zylinderrohr, Deckel, Sensoren, Beschriftung) nur bei Größenänderung platzieren.</summary>
        private void UpdateCanvasGeometry()
        {
            double w = CylinderCanvas.ActualWidth, h = CylinderCanvas.ActualHeight;
            if (w < 200 || h < 150) return;

            _scale = (w - CanvasLeft - 2 * CapW - PistonW - 60) / (2.0 * _params.Stroke); // px pro m
            _inner0 = CanvasLeft + CapW;                                // Innenwand links (Anschlag x = 0)
            _inner1 = _inner0 + PistonW + _params.Stroke * _scale;      // Innenwand rechts (Anschlag x = L)
            _top = h * 0.40 - BarrelH / 2;

            Place(_capLeft, CanvasLeft, _top - 6, CapW, BarrelH + 12);
            Place(_capRight, _inner1, _top - 6, CapW, BarrelH + 12);
            Place(_barrel, _inner0, _top, _inner1 - _inner0, BarrelH);

            double sensorY = _top - 34;
            double s0x = _inner0 + PistonW / 2, s1x = _inner0 + _params.Stroke * _scale + PistonW / 2;
            Place(_s0Visual, s0x - 8, sensorY, 16, 16);
            Place(_s1Visual, s1x - 8, sensorY, 16, 16);
            SetPos(_s0Label, s0x - 7, sensorY - 18);
            SetPos(_s1Label, s1x - 7, sensorY - 18);
            SetPos(_p1Label, _inner0 + 4, _top + BarrelH + 10);
            SetPos(_p2Label, _inner1 - 90, _top + BarrelH + 10);
            SetPos(_valveLabel, CanvasLeft, _top + BarrelH + 44);
            SetPos(_modeLabel, CanvasLeft, _top + BarrelH + 68);
        }

        /// <summary>Bewegliche Teile pro Frame (Kolben, Stange, Kammerfarben, LEDs, Texte).</summary>
        private void RenderScene()
        {
            if (_scale <= 0) return;

            double pistonX = _inner0 + _shown[0] * _scale;
            Place(_piston, pistonX, _top + 2, PistonW, BarrelH - 4);
            Place(_chamber1, _inner0, _top + 2, pistonX - _inner0, BarrelH - 4);
            Place(_chamber2, pistonX + PistonW, _top + 2, _inner1 - pistonX - PistonW, BarrelH - 4);
            _chamber1Brush.Color = PressureColor(_shown[2]);
            _chamber2Brush.Color = PressureColor(_shown[3]);

            double rodLength = _params.Stroke * _scale + CapW + 30;
            Place(_rod, pistonX + PistonW, _top + BarrelH / 2 - 7, rodLength, 14);
            Place(_plate, pistonX + PistonW + rodLength, _top - 10, 12, BarrelH + 20);

            // Endschalter-Anzeige = ZOH-Wert, den die SPS im letzten Takt gelesen hat
            _s0Visual.Fill = _shownPlc.S0 ? LedOn : LedOff;
            _s1Visual.Fill = _shownPlc.S1 ? LedOn : LedOff;

            _p1Label.Text = $"p1 = {_shown[2] / 1e5:F2} bar";
            _p2Label.Text = $"p2 = {_shown[3] / 1e5:F2} bar";
            _valveLabel.Text = _shownPlc.Valve == ValvePosition.Ausfahren
                ? "5/2-Ventil: AUSFAHREN  (Kammer 1 belüftet, Kammer 2 entlüftet)"
                : "5/2-Ventil: EINFAHREN  (Kammer 2 belüftet, Kammer 1 entlüftet)";
            _modeLabel.Text = "Mechanik: " + (_shownMode switch
            {
                PistonMode.AtStopLeft => "Haftung am hinteren Anschlag (x = 0)",
                PistonMode.AtStopRight => "Haftung am vorderen Anschlag (x = L)",
                _ => "freie Fahrt"
            });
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
            return Media.Color.FromRgb(
                (byte)(0x2A + f * (0x4F - 0x2A)),
                (byte)(0x33 + f * (0xA3 - 0x33)),
                (byte)(0x45 + f * (0xFF - 0x45)));
        }

        // ------------------------------------------------------------------ SPS und Status

        private void RenderPlc()
        {
            var steps = new[] { Step0, Step1, Step2, Step3, Step4 };
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i].Background = (int)_shownPlc.Step == i ? StepActive : StepIdle;
            }
            S0Led.Fill = _shownPlc.S0 ? LedOn : LedOff;
            S1Led.Fill = _shownPlc.S1 ? LedOn : LedOff;
            ValveText.Text = "Ventil: " + _shownPlc.Valve;

            bool dwell = _shownPlc.Step is PlcStep.VerweilenHinten or PlcStep.VerweilenVorne;
            TimerText.Text = dwell ? $"TON: {_shownPlc.TimerElapsedTicks * 10} / 200 ms" : "TON: –";
        }

        private void RenderStatus()
        {
            var ci = CultureInfo.InvariantCulture;
            string cycle = _cycleStarts.Count >= 2 ? (_cycleStarts[^1] - _cycleStarts[^2]).ToString("F3", ci) + " s" : "–";
            double force = _shown[2] * _params.AreaPiston - _shown[3] * _params.AreaRod;

            StatusText.Text = string.Format(ci,
                "t = {0,7:F3} s   x = {1,6:F1} mm   v = {2,6:F2} m/s   p1 = {3:F2} bar   p2 = {4:F2} bar   F_Druck = {5,7:F1} N   Zyklen: {6}   Zykluszeit: {7}",
                _displayTime, _shown[0] * 1000, _shown[1], _shown[2] / 1e5, _shown[3] / 1e5, force,
                Math.Max(0, _cycleStarts.Count - 1), cycle);

            var (overshoot, sampleErr, avgIt, maxEv) = _runner.Read(sim => (
                sim.MaxOvershoot,
                sim.MaxSampleTimeError,
                sim.Solver.BisectionCalls > 0 ? (double)sim.Solver.BisectionIterations / sim.Solver.BisectionCalls : 0.0,
                sim.Solver.MaxEventsInOneStep));

            StatusCheck.Text = string.Format(ci,
                "Stöße: {0}   max. Anschlag-Überschreitung: {1:F4} µm   Taktfehler: {2:F3} ms ({3} Takte)   Bisektion: Ø {4:F1} Iterationen   max. Events/Schritt: {5}   Rechenzeit: {6:F1} ms pro sim. s",
                _impactCount, overshoot * 1e6, sampleErr * 1000, _plcIdx, avgIt, maxEv, _runner.ComputeMsPerSimSecond);
        }

        // ------------------------------------------------------------------ Plots

        /// <summary>Plottables einmal anlegen. Sie lesen direkt aus den Puffer-Listen.</summary>
        private void SetupPlots()
        {
            foreach (var plot in AllPlots().Select(p => p.Plot))
            {
                ApplyDarkTheme(plot);
                plot.ShowLegend(ScottPlot.Edge.Right);
            }

            var pp = PlotPosition.Plot;
            pp.Title("Kolbenposition: kontinuierlich vs. SPS-Abtastung (ZOH)");
            pp.Axes.Bottom.Label.Text = "t [s]";
            pp.Axes.Left.Label.Text = "x [mm]";
            AddHLine(pp, 0.0, CGray, "Anschläge 0 / 300 mm", ScottPlot.LinePattern.Dashed);
            AddHLine(pp, 300.0, CGray, "", ScottPlot.LinePattern.Dashed);
            AddLine(pp, _trT, _trX, CBlue, "x(t) kontinuierlich", 2f);
            AddLine(pp, _plcT, _plcX, CGreen, "x_ZOH (10 ms)", 1.5f).ConnectStyle = ScottPlot.ConnectStyle.StepHorizontal;

            var pr = PlotPressure.Plot;
            pr.Title("Kammerdrücke (PT1-Füllmodell, τ = 50 ms)");
            pr.Axes.Bottom.Label.Text = "t [s]";
            pr.Axes.Left.Label.Text = "p [bar]";
            AddLine(pr, _trT, _trP1, CRed, "p1 Kolbenseite", 2f);
            AddLine(pr, _trT, _trP2, CTeal, "p2 Stangenseite", 2f);

            var ph = PlotPhase.Plot;
            ph.Title("Phasenportrait (x, v) der letzten 3 s");
            ph.Axes.Bottom.Label.Text = "x [mm]";
            ph.Axes.Left.Label.Text = "v [m/s]";
            AddLine(ph, _trX, _trV, CBlue, "Trajektorie", 1.5f);
            var before = ph.Add.ScatterPoints(_impX, _impVm);
            before.Color = COrange; before.MarkerSize = 7; before.LegendText = "v⁻ vor dem Stoß";
            var after = ph.Add.ScatterPoints(_impX, _impVp);
            after.Color = CTeal; after.MarkerSize = 7; after.LegendText = "v⁺ = −e·v⁻";
        }

        /// <summary>Zeichnet den sichtbaren Plot (oder alle) neu. Nur Achsen werden angepasst, keine Plottables neu erzeugt.</summary>
        private void RefreshPlots(bool all)
        {
            double tEnd = Math.Max(_displayTime, PlotWindow);
            int tab = PlotTabs.SelectedIndex;

            if (all || tab == 0)
            {
                PlotPosition.Plot.Axes.SetLimits(tEnd - PlotWindow, tEnd, -20, _params.Stroke * 1000 + 20);
                PlotPosition.Refresh();
            }
            if (all || tab == 1)
            {
                PlotPressure.Plot.Axes.SetLimits(tEnd - PlotWindow, tEnd, 0, _params.SupplyPressure / 1e5 + 0.5);
                PlotPressure.Refresh();
            }
            if (all || tab == 2)
            {
                PlotPhase.Refresh(); // feste Achsen (beim Reset gesetzt), Zoomen mit der Maus bleibt erhalten
            }
        }

        private static ScottPlot.Plottables.Scatter AddLine(ScottPlot.Plot plot, List<double> x, List<double> y,
            ScottPlot.Color color, string legend, float width = 2f)
        {
            var sp = plot.Add.ScatterLine(x, y);
            sp.LegendText = legend;
            sp.LineColor = color;
            sp.LineWidth = width;
            sp.MarkerSize = 0;
            return sp;
        }

        private static ScottPlot.Plottables.HorizontalLine AddHLine(ScottPlot.Plot plot, double y, ScottPlot.Color color, string legend,
            ScottPlot.LinePattern pattern, float width = 1.5f)
        {
            var line = plot.Add.HorizontalLine(y);
            line.Color = color;
            line.LineWidth = width;
            line.LinePattern = pattern;
            line.LegendText = legend;
            return line;
        }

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

        // ------------------------------------------------------------------ Export für den Bericht

        private void ExportPng_Click(object sender, RoutedEventArgs e)
        {
            RefreshPlots(all: true);
            string dir = FindDocsFolder();
            Directory.CreateDirectory(dir);
            var files = new (WpfPlot Plot, string Name)[]
            {
                (PlotPosition, "ui_position.png"),
                (PlotPressure, "ui_druecke.png"),
                (PlotPhase, "ui_phasenportrait.png")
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
                if (File.Exists(Path.Combine(dir.FullName, "HybridZeroCrossing.TrackA.csproj")))
                    return Path.Combine(dir.FullName, "docs");
                dir = dir.Parent;
            }
            return Path.Combine(AppContext.BaseDirectory, "docs");
        }
    }
}
