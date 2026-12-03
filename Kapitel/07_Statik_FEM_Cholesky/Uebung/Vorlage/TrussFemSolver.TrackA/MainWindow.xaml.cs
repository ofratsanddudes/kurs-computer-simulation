using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using TrussFemSolver.TrackA.Analysis;
using TrussFemSolver.TrackA.Geometry;
using TrussFemSolver.TrackA.Models;
using TrussFemSolver.TrackA.Rendering;

namespace TrussFemSolver.TrackA
{
    /// <summary>
    /// Hauptfenster: Eingaben (Modellwahl, Laufkatze, Kamera) und Telemetrie.
    /// Rechnen: CraneAnalysis, Zeichnen: FemRenderer (auf Basis meiner T03-Darstellung).
    /// </summary>
    public partial class MainWindow : Window
    {
        private const double TravelStepM = 0.15;   // pro Tick -> 3 m/s bei 50 ms
        private const double ZoomStep = 1.15;      // wie in T03

        private readonly Transform2D _transform = new() { MarginX = 110.0, MarginY = 120.0 };
        private readonly DispatcherTimer _travelTimer;
        private readonly DispatcherTimer _blinkTimer;
        private bool _blinkOn;

        private bool _isPanning;
        private Point _lastMousePos;

        private PortalCrane? _crane;
        private CraneState? _state;

        // Diagramme: aktuelle Kurve + festgehaltene Momentaufnahmen
        private static readonly Brush[] FrozenPalette = { Brushes.LightGray, Brushes.Plum, Brushes.Khaki, Brushes.MediumAquamarine, Brushes.LightCoral, Brushes.SkyBlue };
        private const int MaxFrozenCurves = 6;
        private LoadPathCurve _curve = new("aktuell");
        private readonly List<LoadPathCurve> _frozen = new();

        // Hüllwerte über die Lastfahrt
        private double _envDeflection;
        private double _envMaxAbsForce;
        private double _envUtilization;
        private string _envUtilElement = "-";
        private double _envUtilPosition;

        public MainWindow()
        {
            InitializeComponent();

            // Fenster nie größer als der Bildschirm (sonst liegen Diagramme und Telemetrie unten außerhalb)
            var area = SystemParameters.WorkArea;
            Width = Math.Min(Width, area.Width);
            Height = Math.Min(Height, area.Height);

            _travelTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _travelTimer.Tick += TravelTimer_Tick;

            _blinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _blinkTimer.Tick += BlinkTimer_Tick;

            Loaded += (s, e) =>
            {
                SetCrane(CreateSelectedModel());
                _blinkTimer.Start();
            };
        }

        // =====================================================================
        // MODELLE
        // =====================================================================

        private TrackSide SelectedTrack => CmbTrack.SelectedIndex == 1 ? TrackSide.Bottom : TrackSide.Top;

        private PortalCrane CreateSelectedModel()
        {
            var section = TubeSection.Tube80x5;
            return CmbModelSelection.SelectedIndex switch
            {
                1 => PortalCrane.FromT03(TrussGeometry.CreateIndustrialPrattTruss(), section, "T03: Pratt-Träger 12 m", SelectedTrack),
                2 => PortalCrane.FromT03(TrussGeometry.CreateCantileverCraneTruss(), section, "T03: Auslegerkran 12 m", SelectedTrack),
                _ => PortalCrane.CreateDefault()
            };
        }

        private void SetCrane(PortalCrane crane)
        {
            StopTravel();
            if (crane.Track != SelectedTrack) crane.SetTrack(SelectedTrack);
            _crane = crane;
            _transform.ResetCamera();

            PositionSlider.Minimum = crane.TrackStart;
            PositionSlider.Maximum = crane.TrackEnd;
            PositionSlider.Value = 0.5 * (crane.TrackStart + crane.TrackEnd);

            TxtInfo.Text = $"{crane.Name}: {crane.Model.Nodes.Count} Knoten, {crane.Model.Elements.Count} Stäbe";
            _frozen.Clear(); // andere Laufbahn -> alte Kurven nicht mehr vergleichbar
            ResetEnvelope();
            RunSimulation();
        }

        private void RunSimulation()
        {
            if (_crane == null) return;

            try
            {
                _state = CraneAnalysis.Evaluate(_crane, PositionSlider.Value, LoadSlider.Value * 1000.0);
                UpdateEnvelope(_state);
                _curve.Add(_state);
                UpdateTelemetry();
                Redraw();
                RedrawCharts();
            }
            catch (InvalidOperationException ex)
            {
                // Mechanismus (K_ff nicht positiv definit) -> sauber melden statt abstürzen
                StopTravel();
                _state = null;
                TrussCanvas.Children.Clear();
                EquilibriumStatus.Text = "Keine Lösung: K_ff nicht positiv definit (Mechanismus)";
                EquilibriumStatus.Foreground = Brushes.OrangeRed;
                MessageBox.Show(this, ex.Message, "FEM Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // =====================================================================
        // ZEICHNEN
        // =====================================================================

        private void Redraw()
        {
            if (_crane == null || _state == null || TrussCanvas.ActualWidth < 10 || TrussCanvas.ActualHeight < 10)
                return;

            // Auto-Fit (wie in T03) über den unverformten UND den überhöht verformten Träger,
            // damit er auch bei Überlast und großer Überhöhung im Bild bleibt; Zoom/Pan bleiben erhalten
            double s = DeformScaleSlider.Value;
            var u = _state.Solution.Displacements;
            var xs = _crane.Model.Nodes.SelectMany(n => new[] { n.X, n.X + u[n.DofX] * s }).ToList();
            var ys = _crane.Model.Nodes.SelectMany(n => new[] { n.Y, n.Y + u[n.DofY] * s }).ToList();
            _transform.Update(xs.Min(), xs.Max(), ys.Min(), ys.Max(), TrussCanvas.ActualWidth, TrussCanvas.ActualHeight);

            FemRenderer.Render(TrussCanvas, _crane, _state, _transform,
                DeformScaleSlider.Value, ShowLabelsCheck.IsChecked == true, _blinkOn);
        }

        // =====================================================================
        // DIAGRAMME (live, unter dem Kran)
        // =====================================================================

        private void RedrawCharts()
        {
            if (_crane == null) return;

            var frozen = _frozen.Select((c, i) => new ChartSeries(c, FrozenPalette[i % FrozenPalette.Length], true)).ToList();
            double? x = _state?.Position;

            ChartRenderer.Render(ChartDeflection, "Größte Durchbiegung [mm]", p => p.DeflectionMm,
                frozen.Append(new ChartSeries(_curve, RenderStyles.NodeFill, false)).ToList(),
                _crane.TrackStart, _crane.TrackEnd, null, null, x);

            ChartRenderer.Render(ChartUtilization, "Knickausnutzung η = |N| / N_knick [–]", p => p.Utilization,
                frozen.Append(new ChartSeries(_curve, Brushes.Orange, false)).ToList(),
                _crane.TrackStart, _crane.TrackEnd, 1.0, "η = 1: Knicken", x);
        }

        private void Charts_SizeChanged(object sender, SizeChangedEventArgs e) => RedrawCharts();

        private void BtnFreezeCurve_Click(object sender, RoutedEventArgs e)
        {
            if (_curve.Count < 2)
            {
                TxtInfo.Text = "Erst eine Kurve aufnehmen (Lastfahrt starten oder Position verschieben).";
                return;
            }
            if (_frozen.Count >= MaxFrozenCurves) _frozen.RemoveAt(0);
            _frozen.Add(_curve.Snapshot(_curve.Label));
            TxtInfo.Text = $"Kurve festgehalten: {_curve.Label}";
            RedrawCharts();
        }

        private void BtnClearFrozen_Click(object sender, RoutedEventArgs e)
        {
            _frozen.Clear();
            RedrawCharts();
        }

        private void BtnSaveCharts_Click(object sender, RoutedEventArgs e) => SavePng(ChartsBorder, "lastfahrt_huellkurven.png");

        private void BtnSaveCrane_Click(object sender, RoutedEventArgs e) => SavePng(CraneBorder, $"verformung_{LoadSlider.Value:0}kN.png");

        private void SavePng(FrameworkElement element, string defaultName)
        {
            var dialog = new SaveFileDialog { Filter = "PNG-Bild (*.png)|*.png", FileName = defaultName, Title = "Als PNG speichern" };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                PngExporter.Save(element, dialog.FileName);
                TxtInfo.Text = $"Gespeichert: {System.IO.Path.GetFileName(dialog.FileName)}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Speichern fehlgeschlagen:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // =====================================================================
        // TELEMETRIE
        // =====================================================================

        private string CurveLabel() => $"F = {LoadSlider.Value:0} kN, {(SelectedTrack == TrackSide.Top ? "Obergurt" : "Untergurt")}";

        private void ResetEnvelope()
        {
            _curve = new LoadPathCurve(CurveLabel()); // neue Laststufe / neue Fahrt = neue Kurve
            _envDeflection = 0.0;
            _envMaxAbsForce = 0.0;
            _envUtilization = 0.0;
            _envUtilElement = "-";
            _envUtilPosition = 0.0;
        }

        private void UpdateEnvelope(CraneState st)
        {
            _envDeflection = Math.Min(_envDeflection, st.MinDeflectionY);
            _envMaxAbsForce = Math.Max(_envMaxAbsForce, st.MaxAbsForce);
            if (st.Critical != null && st.Critical.Utilization > _envUtilization)
            {
                _envUtilization = st.Critical.Utilization;
                _envUtilElement = $"S{st.Critical.ElementId}";
                _envUtilPosition = st.Position;
            }
        }

        private void UpdateTelemetry()
        {
            if (_state == null || _crane == null) return;
            var st = _state;
            var model = _crane.Model;

            string lowest = _crane.NameOf(model.Nodes.First(n => n.Id == st.MinDeflectionNodeId));
            DispStatus.Text = $"Max. Durchbiegung: {-st.MinDeflectionY * 1000.0:F2} mm ({lowest})";
            ForceStatus.Text = $"max. Zug {st.MaxTension / 1000.0:F1} kN | max. Druck {st.MaxCompression / 1000.0:F1} kN";

            if (st.Critical != null)
            {
                var c = st.Critical;
                BucklingStatus.Text = $"Knicknachweis: η = {c.Utilization:F2} (S{c.ElementId}, N_knick = {c.CriticalLoad / 1000.0:F1} kN) "
                                      + (c.IsBuckling ? "KNICKGEFAHR" : "sicher");
                BucklingStatus.Foreground = c.IsBuckling ? Brushes.OrangeRed
                    : c.Utilization > 0.8 ? Brushes.Orange
                    : Brushes.LightGreen;
            }

            EquilibriumStatus.Text = st.IsEquilibriumSatisfied
                ? $"Gleichgewicht OK: ΣFx = {st.SumFx:E1} N, ΣFy = {st.SumFy:E1} N, ΣM = {st.SumMoment:E1} Nm"
                : $"Ungleichgewicht: ΣFx = {st.SumFx:E2} N, ΣFy = {st.SumFy:E2} N, ΣM = {st.SumMoment:E2} Nm";
            EquilibriumStatus.Foreground = st.IsEquilibriumSatisfied ? Brushes.LightGreen : Brushes.OrangeRed;

            var reactions = model.Nodes
                .Where(n => model.FixedDofs.Contains(n.DofX) || model.FixedDofs.Contains(n.DofY))
                .Select(n =>
                {
                    double rx = st.Solution.ReactionForces.GetValueOrDefault(n.DofX, 0.0) / 1000.0;
                    double ry = st.Solution.ReactionForces.GetValueOrDefault(n.DofY, 0.0) / 1000.0;
                    return $"{_crane.NameOf(n)}: Fx = {rx:F2} kN, Fy = {ry:F2} kN";
                });
            ReactionStatus.Text = "Auflagerkräfte: " + string.Join(" | ", reactions);

            EnvelopeStatus.Text = $"Hüllwerte seit Reset: max. Durchbiegung {-_envDeflection * 1000.0:F2} mm, " +
                                  $"max. |N| {_envMaxAbsForce / 1000.0:F1} kN, η_max {_envUtilization:F2} ({_envUtilElement} bei x = {_envUtilPosition:F2} m)";
        }

        // =====================================================================
        // LASTFAHRT & BLINKEN
        // =====================================================================

        private void TravelTimer_Tick(object? sender, EventArgs e)
        {
            double next = PositionSlider.Value + TravelStepM;
            if (next >= PositionSlider.Maximum)
            {
                PositionSlider.Value = PositionSlider.Maximum;
                StopTravel();
                return;
            }
            PositionSlider.Value = next; // löst RunSimulation() aus
        }

        private void BlinkTimer_Tick(object? sender, EventArgs e)
        {
            if (_state?.AnyBuckling != true) return;
            _blinkOn = !_blinkOn;
            Redraw();
        }

        private void StartTravel()
        {
            if (PositionSlider.Value >= PositionSlider.Maximum - 1e-9)
                PositionSlider.Value = PositionSlider.Minimum;
            ResetEnvelope();
            _travelTimer.Start();
            TravelButton.Content = "⏸ Lastfahrt anhalten";
        }

        private void StopTravel()
        {
            _travelTimer?.Stop();
            if (TravelButton != null) TravelButton.Content = "▶ Lastfahrt starten";
        }

        private void Travel_Click(object sender, RoutedEventArgs e)
        {
            if (_travelTimer.IsEnabled) StopTravel();
            else StartTravel();
        }

        // =====================================================================
        // MAUS: ZOOM & PAN (aus T03 übernommen)
        // =====================================================================

        private void TrussCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Right && e.ChangedButton != MouseButton.Middle) return;

            _isPanning = true;
            _lastMousePos = e.GetPosition(TrussCanvas);
            TrussCanvas.CaptureMouse();
            TrussCanvas.Cursor = Cursors.SizeAll;
        }

        private void TrussCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isPanning) return;

            Point mousePos = e.GetPosition(TrussCanvas);
            Vector delta = mousePos - _lastMousePos;
            _lastMousePos = mousePos;
            _transform.PanBy(delta.X, delta.Y);
            Redraw();
        }

        private void TrussCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isPanning || (e.ChangedButton != MouseButton.Right && e.ChangedButton != MouseButton.Middle)) return;

            _isPanning = false;
            TrussCanvas.ReleaseMouseCapture();
            TrussCanvas.Cursor = Cursors.Arrow;
            TxtInfo.Text = $"Ansicht verschoben. Zoom: {_transform.Zoom * 100:F0} %";
        }

        private void TrussCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            Point mousePos = e.GetPosition(TrussCanvas);
            _transform.ZoomAt(mousePos.X, mousePos.Y, e.Delta > 0 ? ZoomStep : 1.0 / ZoomStep);
            TxtInfo.Text = $"Zoom: {_transform.Zoom * 100:F0} %";
            Redraw();
        }

        private void BtnResetView_Click(object sender, RoutedEventArgs e)
        {
            _transform.ResetCamera();
            TxtInfo.Text = "Ansicht zurückgesetzt.";
            Redraw();
        }

        private void TrussCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => Redraw();

        // =====================================================================
        // STEUERELEMENTE
        // =====================================================================

        private void CmbModelSelection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            SetCrane(CreateSelectedModel());
        }

        private void CmbTrack_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _crane == null) return;
            StopTravel();
            _crane.SetTrack(SelectedTrack);
            PositionSlider.Minimum = _crane.TrackStart;
            PositionSlider.Maximum = _crane.TrackEnd;
            ResetEnvelope(); // neue Laufbahn = neue Kurve
            RunSimulation();
        }

        private void LoadSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtLoad != null) TxtLoad.Text = $"F = {LoadSlider.Value:F0} kN";
            if (!IsLoaded) return;
            ResetEnvelope(); // Hüllwerte gelten jeweils für eine Laststufe
            RunSimulation();
        }

        private void PositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtPosition != null) TxtPosition.Text = $"x = {PositionSlider.Value:F2} m";
            if (!IsLoaded) return;
            RunSimulation();
        }

        private void DeformScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtScale != null) TxtScale.Text = $"Überhöhung {(int)DeformScaleSlider.Value}x";
            if (!IsLoaded) return;
            Redraw();
        }

        private void ShowLabels_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            Redraw();
        }

        private void NominalLoad_Click(object sender, RoutedEventArgs e) => LoadSlider.Value = CraneAnalysis.NominalLoadN / 1000.0;

        private void Overload_Click(object sender, RoutedEventArgs e) => LoadSlider.Value = CraneAnalysis.OverloadN / 1000.0;

        private void ResetEnvelope_Click(object sender, RoutedEventArgs e)
        {
            ResetEnvelope();
            if (_state != null)
            {
                UpdateEnvelope(_state);
                _curve.Add(_state);
            }
            UpdateTelemetry();
            RedrawCharts();
        }

        // =====================================================================
        // JSON (Format meines T03-TrussSerializer)
        // =====================================================================

        private void BtnLoadJson_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "JSON-Dateien (*.json)|*.json", Title = "T03-Tragwerk laden" };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                var truss = TrussSerializer.Load(dialog.FileName);
                SetCrane(PortalCrane.FromT03(truss, TubeSection.Tube80x5, $"T03: {System.IO.Path.GetFileName(dialog.FileName)}", SelectedTrack));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException)
            {
                MessageBox.Show(this, "Laden fehlgeschlagen:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSaveJson_Click(object sender, RoutedEventArgs e)
        {
            if (_crane?.Geometry == null) return;

            var dialog = new SaveFileDialog { Filter = "JSON-Dateien (*.json)|*.json", FileName = "portalkran.json", Title = "Tragwerk als T03-JSON speichern" };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                TrussSerializer.Save(_crane.Geometry, dialog.FileName);
                TxtInfo.Text = $"Gespeichert: {System.IO.Path.GetFileName(dialog.FileName)} (in der T03-App öffenbar)";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Speichern fehlgeschlagen:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
