using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MultithreadingBenchmark.TrackB.Benchmarks;
using MultithreadingBenchmark.TrackB.Simulation;

namespace MultithreadingBenchmark.TrackB
{
    /// <summary>Gemittelte Telemetrie eines Anzeige-Frames (Worker -> UI via IProgress).</summary>
    public record FrameTelemetry(
        long Step,
        double MsPerStep,
        double GridMs,
        double ForceMs,
        double StepsPerSecond,
        int Threads,
        double LiveSpeedup);

    public partial class MainWindow : Window
    {
        private const int BitmapSize = 700;
        private const double Dt = 0.016;
        private const double FrameIntervalMs = 33.0;   // UI-Update gedrosselt auf ca. 30 Hz
        private const int BenchmarkSteps = 20;

        private SwarmSimulation _sim;
        private readonly WriteableBitmap _bitmap;
        private readonly Int32Rect _bitmapRect = new(0, 0, BitmapSize, BitmapSize);

        // Pixel-Double-Buffering: Worker zeichnet in _backBuffer, UI kopiert _frontBuffer in die Bitmap
        private uint[] _frontBuffer = new uint[BitmapSize * BitmapSize];
        private uint[] _backBuffer = new uint[BitmapSize * BitmapSize];
        private readonly object _frameLock = new();
        private int _framePending;   // 1 = UI hat den letzten Frame noch nicht abgeholt

        // Live-Parameter: vom UI-Thread geschrieben, vom Worker einmal pro Schritt gelesen
        private volatile bool _useParallel = true;
        private volatile int _threads;

        private CancellationTokenSource? _cts;
        private bool _isRunning;
        private readonly ObservableCollection<ScalingResult> _scalingRows = new();

        public MainWindow()
        {
            InitializeComponent();

            int cores = Environment.ProcessorCount;
            SliderThreads.Maximum = Math.Max(2, cores * 2);
            SliderThreads.Value = cores;
            TxtThreads.Text = cores.ToString();
            _threads = cores;
            TxtSubHeader.Text = $"Host-System: {cores} logische Prozessorkerne | Kreishindernisse: {SwarmSimulation.DefaultObstacles.Count}";

            _bitmap = new WriteableBitmap(BitmapSize, BitmapSize, 96, 96, PixelFormats.Bgra32, null);
            AgentImage.Source = _bitmap;
            ScalingGrid.ItemsSource = _scalingRows;

            _sim = new SwarmSimulation(SelectedAgentCount);
            RenderStatic();
            TxtStatus.Text = $"Bereit. N = {_sim.Count:N0} Agenten initialisiert (Seed 42).";
        }

        private int SelectedAgentCount =>
            CmbAgentCount.SelectedItem is ComboBoxItem { Tag: string tag } ? int.Parse(tag) : 100_000;

        // ------------------------------------------------------------------
        // Rendering
        // ------------------------------------------------------------------

        /// <summary>Nur aufrufen, wenn kein Worker läuft.</summary>
        private void RenderStatic()
        {
            _sim.RenderToPixelBuffer(_frontBuffer, BitmapSize, BitmapSize);
            _bitmap.WritePixels(_bitmapRect, _frontBuffer, BitmapSize * sizeof(uint), 0);
        }

        /// <summary>Läuft auf dem UI-Thread (Progress&lt;T&gt; marshallt über den SynchronizationContext).</summary>
        private void OnFrame(FrameTelemetry t)
        {
            Interlocked.Exchange(ref _framePending, 0);
            if (!_isRunning) return;   // verspätete Meldung nach dem Not-Aus ignorieren

            lock (_frameLock)
            {
                _bitmap.WritePixels(_bitmapRect, _frontBuffer, BitmapSize * sizeof(uint), 0);
            }

            bool parallel = t.Threads > 1;
            double gridShare = t.GridMs / Math.Max(1e-9, t.MsPerStep);

            TxtMode.Text = parallel ? $"Modus: Parallel.For, p = {t.Threads}" : "Modus: sequentiell (1 Thread)";
            TxtStepTime.Text = $"Schrittzeit:        {t.MsPerStep,7:F2} ms";
            TxtGridForce.Text = $"  Grid (seriell):   {t.GridMs,7:F2} ms\n  Kräfte (TPL):     {t.ForceMs,7:F2} ms";
            TxtFps.Text = $"Durchsatz:          {t.StepsPerSecond,7:F1} Steps/s";
            TxtSpeedup.Text = parallel
                ? $"Live-Speedup S(p):  {t.LiveSpeedup,7:F2} x"
                : "Live-Speedup S(p):     1.00 x (Referenz T1)";
            TxtAmdahlS.Text = parallel
                ? $"Serieller Anteil s: {Amdahl.SerialFraction(t.LiveSpeedup, t.Threads) * 100,7:F1} %  (Grid: {gridShare * 100:F1} %)"
                : $"Serieller Anteil s:      --   (Grid: {gridShare * 100:F1} %)";
            TxtStatus.Text = $"Schritt {t.Step:N0} | Ziel ({_sim.Target.X:F0}, {_sim.Target.Y:F0}) | N = {_sim.Count:N0}";
        }

        // ------------------------------------------------------------------
        // Echtzeit-Simulation (B.3)
        // ------------------------------------------------------------------

        private async void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            using var cts = new CancellationTokenSource();
            _cts = cts;
            CancellationToken token = cts.Token;
            SetRunning(true);
            _framePending = 0;
            TxtStatus.Text = "Echtzeit-Simulation läuft im Hintergrund...";

            // UI-Werte hier auf dem UI-Thread lesen, nicht im Worker
            var progress = new Progress<FrameTelemetry>(OnFrame);
            SwarmSimulation sim = _sim;
            int maxThreads = (int)SliderThreads.Maximum;

            try
            {
                await Task.Run(() => RunLoop(sim, maxThreads, progress, token), token);
            }
            catch (OperationCanceledException)
            {
                TxtStatus.Text = $"Simulation durch Benutzer (Not-Aus) gestoppt – Schritt {sim.StepCount:N0}.";
            }
            finally
            {
                _cts = null;
                SetRunning(false);
                RenderStatic();
            }
        }

        /// <summary>Endlosschleife im Hintergrund-Thread. Endet nur über das CancellationToken.</summary>
        private void RunLoop(SwarmSimulation sim, int maxThreads, IProgress<FrameTelemetry> progress, CancellationToken token)
        {
            // gleitender Mittelwert der Schrittzeit je Thread-Anzahl -> Live-Speedup T1/Tp
            var ema = new double[maxThreads + 1];

            // Referenz T1: drei sequentielle Schritte vor dem Start
            for (int k = 0; k < 3; k++)
            {
                long t = Stopwatch.GetTimestamp();
                sim.Step(Dt, 1, token);
                UpdateEma(ema, 1, Stopwatch.GetElapsedTime(t).TotalMilliseconds);
            }

            var frameClock = Stopwatch.StartNew();
            int steps = 0;
            double sumMs = 0, sumGrid = 0, sumForce = 0;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                int p = _useParallel ? Math.Clamp(_threads, 1, ema.Length - 1) : 1;

                long t0 = Stopwatch.GetTimestamp();
                sim.Step(Dt, p, token);
                double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;

                UpdateEma(ema, p, ms);
                steps++;
                sumMs += ms;
                sumGrid += sim.LastGridMs;
                sumForce += sim.LastForceMs;

                // Gedrosselte Rückmeldung: max. ca. 30 Hz und nur, wenn die UI den letzten Frame abgeholt hat
                if (frameClock.Elapsed.TotalMilliseconds >= FrameIntervalMs &&
                    Interlocked.CompareExchange(ref _framePending, 1, 0) == 0)
                {
                    sim.RenderToPixelBuffer(_backBuffer, BitmapSize, BitmapSize);
                    lock (_frameLock)
                    {
                        (_backBuffer, _frontBuffer) = (_frontBuffer, _backBuffer);
                    }

                    double speedup = p > 1 && ema[p] > 0 ? ema[1] / ema[p] : 1.0;
                    progress.Report(new FrameTelemetry(
                        sim.StepCount,
                        sumMs / steps,
                        sumGrid / steps,
                        sumForce / steps,
                        steps * 1000.0 / frameClock.Elapsed.TotalMilliseconds,
                        p,
                        speedup));

                    steps = 0;
                    sumMs = sumGrid = sumForce = 0;
                    frameClock.Restart();
                }
            }
        }

        private static void UpdateEma(double[] ema, int p, double ms)
        {
            ema[p] = ema[p] == 0 ? ms : 0.9 * ema[p] + 0.1 * ms;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            BtnCancel.IsEnabled = false;
        }

        // ------------------------------------------------------------------
        // Skalierungsreihe (B.4)
        // ------------------------------------------------------------------

        private async void BtnRunScaling_Click(object sender, RoutedEventArgs e)
        {
            using var cts = new CancellationTokenSource();
            _cts = cts;
            CancellationToken token = cts.Token;
            SetRunning(true);
            _scalingRows.Clear();

            int n = SelectedAgentCount;
            int[] threadCounts = SwarmBenchmark.DefaultThreadCounts(Environment.ProcessorCount);
            var progress = new Progress<ScalingResult>(r =>
            {
                _scalingRows.Add(r);
                TxtStatus.Text = $"Skalierungsreihe: p = {r.Threads} gemessen ({r.MsPerStep:F2} ms/Schritt)...";
            });

            TxtStatus.Text = $"Skalierungsreihe läuft (N = {n:N0}, p = {string.Join(", ", threadCounts)})...";
            try
            {
                var results = await Task.Run(
                    () => SwarmBenchmark.RunScalingSeries(n, BenchmarkSteps, Dt, threadCounts, 3, progress, token), token);

                var best = results.MaxBy(r => r.Speedup)!;
                TxtStatus.Text = $"Skalierungsreihe fertig: max. Speedup {best.Speedup:F2} x bei p = {best.Threads}.";
            }
            catch (OperationCanceledException)
            {
                TxtStatus.Text = "Skalierungsreihe durch Benutzer (Not-Aus) abgebrochen.";
            }
            finally
            {
                _cts = null;
                SetRunning(false);
            }
        }

        // ------------------------------------------------------------------
        // UI-Ereignisse
        // ------------------------------------------------------------------

        private void SetRunning(bool running)
        {
            _isRunning = running;
            BtnStart.IsEnabled = !running;
            BtnRunScaling.IsEnabled = !running;
            BtnReset.IsEnabled = !running;
            CmbAgentCount.IsEnabled = !running;
            BtnCancel.IsEnabled = running;
        }

        private void AgentImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(AgentImage);
            if (AgentImage.ActualWidth <= 0 || AgentImage.ActualHeight <= 0) return;

            _sim.SetTarget(pos.X / AgentImage.ActualWidth * SwarmSimulation.WorldSize,
                           pos.Y / AgentImage.ActualHeight * SwarmSimulation.WorldSize);

            if (!_isRunning)
            {
                RenderStatic();
                TxtStatus.Text = $"Zielpunkt gesetzt: ({_sim.Target.X:F0}, {_sim.Target.Y:F0}).";
            }
        }

        private void ChkUseParallel_Changed(object sender, RoutedEventArgs e)
        {
            _useParallel = ((CheckBox)sender).IsChecked == true;
        }

        private void SliderThreads_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            _threads = (int)e.NewValue;
            if (TxtThreads != null) TxtThreads.Text = _threads.ToString();
        }

        private void CmbAgentCount_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _isRunning) return;
            ResetSimulation();
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e) => ResetSimulation();

        /// <summary>Speichert das Fenster als PNG in den docs-Ordner des Projekts (für das README).</summary>
        private void BtnSavePng_Click(object sender, RoutedEventArgs e)
        {
            string name = !_isRunning ? "skalierung.png"
                : _useParallel && _threads > 1 ? "dashboard_parallel.png"
                : "dashboard_sequentiell.png";

            var root = (FrameworkElement)Content;
            int w = (int)ActualWidth, h = (int)ActualHeight;
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Background, null, new Rect(0, 0, w, h));
                dc.DrawRectangle(new VisualBrush(root), null, new Rect(root.Margin.Left, root.Margin.Top, root.ActualWidth, root.ActualHeight));
            }
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);

            string dir = FindDocsFolder();
            Directory.CreateDirectory(dir);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using (var fs = File.Create(Path.Combine(dir, name)))
            {
                encoder.Save(fs);
            }
            TxtStatus.Text = $"{name} gespeichert in {dir}";
        }

        /// <summary>Sucht vom Ausgabeordner (bin/...) aufwärts den Projektordner und liefert dessen docs-Unterordner.</summary>
        private static string FindDocsFolder()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "MultithreadingBenchmark.TrackB.csproj")))
                    return Path.Combine(dir.FullName, "docs");
                dir = dir.Parent;
            }
            return Path.Combine(AppContext.BaseDirectory, "docs");
        }

        private void ResetSimulation()
        {
            _sim = new SwarmSimulation(SelectedAgentCount);
            RenderStatic();
            TxtStatus.Text = $"Horde zurückgesetzt: N = {_sim.Count:N0} Agenten (Seed 42).";
        }
    }
}
