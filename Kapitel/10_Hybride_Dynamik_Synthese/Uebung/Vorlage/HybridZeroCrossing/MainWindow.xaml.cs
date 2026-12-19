using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using HybridZeroCrossing.Hybrid;
using HybridZeroCrossing.Models;
using ScottPlot;

namespace HybridZeroCrossing
{
    public partial class MainWindow : Window
    {
        private readonly BouncingContactModel _model = new();
        // Echtzeit-Takt: CompositionTarget.Rendering läuft synchron zur Bildwiederholrate des Monitors.
        // Die Simulation rechnet so viele feste Schritte h, wie seit dem letzten Frame Echtzeit vergangen ist.
        private TimeSpan _lastRenderTime = TimeSpan.Zero;
        private double _timeAccumulator = 0.0;       // noch nicht simulierte Echtzeit [s]
        private double _plotAccumulator = 0.0;       // Zeit seit dem letzten Plot-Update [s]
        private const double PlotInterval = 0.05;    // Plot mit 20 Hz statt in jedem Frame

        private double[] _state = new double[2]; // [y, v]
        private double _simTime = 0.0;
        private bool _isRunning = false;

        // Telemetrie-Puffer für ScottPlot (Stufe 1 - Aufgabe 1.3)
        private readonly List<double> _timeLog = new();
        private readonly List<double> _energyLog = new();
        private readonly List<double> _heightLog = new();
        private readonly List<double> _zohHeightLog = new();

        public MainWindow()
        {
            InitializeComponent();
            ApplyDarkTheme(EnergyPlot.Plot);
            System.Windows.Media.CompositionTarget.Rendering += OnRendering;
            Closed += (s, e) => System.Windows.Media.CompositionTarget.Rendering -= OnRendering;

            Loaded += (s, e) => ResetSimulation();
        }

        private void ResetSimulation()
        {
            _isRunning = false;
            _timeAccumulator = 0.0;
            StartPauseBtn.Content = "Start";

            double h0 = HeightSlider?.Value ?? 5.0;
            double e = RestitutionSlider?.Value ?? 0.8;

            _model.Restitution = e;
            _model.Reset(h0, 0.0);

            _state[0] = h0;
            _state[1] = 0.0;
            _simTime = 0.0;

            _timeLog.Clear();
            _energyLog.Clear();
            _heightLog.Clear();
            _zohHeightLog.Clear();

            _timeLog.Add(_simTime);
            _energyLog.Add(_model.ComputeTotalEnergy(_state));
            _heightLog.Add(_state[0]);
            _zohHeightLog.Add(_model.DiscreteStates[0]);

            UpdateVisuals();
            UpdatePlot();
        }

        private void StartPause_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = !_isRunning;
            _timeAccumulator = 0.0;
            StartPauseBtn.Content = _isRunning ? "Pause" : "Start";
        }

        private void Kick_Click(object sender, RoutedEventArgs e)
        {
            // Vertikaler Impuls nach oben (Stufe 1 - Aufgabe 1.2)
            _model.ApplyVerticalImpulse(ref _state, deltaV: 6.0);
            UpdateVisuals();
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            ResetSimulation();
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            // Rendering kann mehrmals pro Frame feuern -> nur bei neuem Frame-Zeitstempel weiterrechnen
            TimeSpan now = ((System.Windows.Media.RenderingEventArgs)e).RenderingTime;
            if (now == _lastRenderTime) return;
            double frameDt = _lastRenderTime == TimeSpan.Zero ? 0.0 : (now - _lastRenderTime).TotalSeconds;
            _lastRenderTime = now;
            if (!_isRunning) return;

            // Nach Fenster-Verschieben o. Ä. keine riesigen Nachhol-Sprünge
            _timeAccumulator += Math.Min(frameDt, 0.1);

            int mode = MethodSelector.SelectedIndex;
            // Im naiven Modus größere Schrittweite h = 0.048 s testen, damit die Bodenpenetration deutlich sichtbar wird
            double h = mode == 2 ? 0.048 : 0.016;

            bool stepped = false;
            while (_timeAccumulator >= h)
            {
                _timeAccumulator -= h;
                SimulationStep(mode, h);
                stepped = true;
            }
            if (!stepped) return;

            UpdateVisuals();

            _plotAccumulator += Math.Min(frameDt, 0.1);
            if (_plotAccumulator >= PlotInterval)
            {
                _plotAccumulator = 0.0;
                UpdatePlot();
            }
        }

        private void SimulationStep(int mode, double h)
        {
            if (mode == 0)
            {
                _state = _model.StepWithDiscreteSampleTime(_simTime, _state, h, out _, out _);
            }
            else if (mode == 1)
            {
                _state = _model.StepUnclampedSampling(_simTime, _state, h, out _, out _);
            }
            else
            {
                _state = _model.StepNaive(_simTime, _state, h, out _, out _);
            }

            _simTime += h;

            _timeLog.Add(_simTime);
            _energyLog.Add(_model.ComputeTotalEnergy(_state));
            _heightLog.Add(_state[0]);
            _zohHeightLog.Add(_model.DiscreteStates[0]);
        }

        private void UpdatePlot()
        {
            if (EnergyPlot == null || _timeLog.Count < 2) return;

            EnergyPlot.Plot.Clear();
            double[] ts = _timeLog.ToArray();
            double[] es = _energyLog.ToArray();

            var sigE = EnergyPlot.Plot.Add.Scatter(ts, es);
            sigE.Color = Colors.Crimson;
            sigE.LineWidth = 2;
            sigE.MarkerSize = 0;
            sigE.LegendText = "Gesamtenergie E_tot(t) [J]";

            // [Stufe 1 - Aufgabe 1.3] Ballhöhe und ZOH-Abtastkurve, beide mit Faktor 10 skaliert
            double[] ys = _heightLog.Select(y => 10.0 * y).ToArray();
            double[] yzoh = _zohHeightLog.Select(y => 10.0 * y).ToArray();

            var sigY = EnergyPlot.Plot.Add.Scatter(ts, ys);
            sigY.Color = Colors.DodgerBlue;
            sigY.LineWidth = 1.5f;
            sigY.MarkerSize = 0;
            sigY.LegendText = "Ballhöhe 10·y(t) [m] (kontinuierlich)";

            var sigZoh = EnergyPlot.Plot.Add.Scatter(ts, yzoh);
            sigZoh.Color = Colors.ForestGreen;
            sigZoh.LineWidth = 1.5f;
            sigZoh.MarkerSize = 0;
            sigZoh.LegendText = "ZOH-Abtastung 10·y_ZOH(t) [m]";

            EnergyPlot.Plot.Title("Hybride Energie-Stufenfunktion E_tot(t) & Trajektorie");
            EnergyPlot.Plot.XLabel("Simulationszeit t [s]");
            EnergyPlot.Plot.YLabel("E_tot [J]  |  10·y [m]");
            EnergyPlot.Plot.ShowLegend();
            EnergyPlot.Plot.Axes.AutoScale();
            EnergyPlot.Refresh();
        }

        /// <summary>Dark Mode für ScottPlot (bleibt nach Plot.Clear() erhalten).</summary>
        private static void ApplyDarkTheme(Plot plot)
        {
            plot.FigureBackground.Color = Color.FromHex("#252526");
            plot.DataBackground.Color = Color.FromHex("#1E1E1E");
            plot.Axes.Color(Color.FromHex("#D7D7D7"));
            plot.Grid.MajorLineColor = Color.FromHex("#3A3A3A");
            plot.Legend.BackgroundColor = Color.FromHex("#2D2D2D");
            plot.Legend.FontColor = Color.FromHex("#E0E0E0");
            plot.Legend.OutlineColor = Color.FromHex("#4A4A4A");
        }

        private void UpdateVisuals()
        {
            double canvasW = SimCanvas.ActualWidth;
            double canvasH = SimCanvas.ActualHeight;
            if (canvasW < 20 || canvasH < 20) return;

            double groundMargin = 60.0;
            double groundY = canvasH - groundMargin;

            // Boden zeichnen
            GroundLine.X1 = 20;
            GroundLine.Y1 = groundY;
            GroundLine.X2 = canvasW - 20;
            GroundLine.Y2 = groundY;

            // Skalierung: 8 Meter entsprechen (groundY - 60)
            double maxMeters = 8.0;
            double meterToPixel = (groundY - 60.0) / maxMeters;

            double ballRadiusPixels = _model.Radius * meterToPixel * 3.0; // Vergrößert für Sichtbarkeit
            if (ballRadiusPixels < 12) ballRadiusPixels = 12;

            BallVisual.Width = 2 * ballRadiusPixels;
            BallVisual.Height = 2 * ballRadiusPixels;

            double ballCenterYPixels = groundY - (_state[0] * meterToPixel);
            double ballCenterXPixels = canvasW / 2.0;

            Canvas.SetLeft(BallVisual, ballCenterXPixels - ballRadiusPixels);
            Canvas.SetTop(BallVisual, ballCenterYPixels - ballRadiusPixels);

            // Telemetrie
            TimeText.Text = $"Zeit t: {_simTime:F2} s";
            PosText.Text = $"Höhe y: {_state[0]:F3} m";
            VelText.Text = $"Geschw. v: {_state[1]:F2} m/s";
            BouncesText.Text = $"Stöße: {_model.BounceCount} | ZOH-Takte: {_model.SampleCount}";
            PenetrationText.Text = $"Max. Penetr.: {_model.MaxPenetration * 1000.0:F2} mm | Taktfehler: {_model.MaxSampleTimeError * 1000.0:F2} ms";

            double energy = _model.ComputeTotalEnergy(_state);
            string ratioStr = _model.LastEnergyRatio > 0
                ? $"{_model.LastEnergyRatio:F4} (Soll e²={_model.Restitution * _model.Restitution:F2})"
                : "--";
            EnergyText.Text = $"E_tot: {energy:F2} J (E+/E-: {ratioStr})";
        }

        private void RestitutionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded || RestitutionText == null) return;
            RestitutionText.Text = $"{RestitutionSlider.Value:F2}";
            _model.Restitution = RestitutionSlider.Value;
        }

        private void HeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded || HeightText == null) return;
            HeightText.Text = $"{HeightSlider.Value:F1} m";
            if (!_isRunning) ResetSimulation();
        }

        private void SimCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateVisuals();
        }
    }
}
