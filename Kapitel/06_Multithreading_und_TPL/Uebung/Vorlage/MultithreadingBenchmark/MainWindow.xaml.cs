using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MultithreadingBenchmark.Benchmarks;
using MultithreadingBenchmark.Simulation;

namespace MultithreadingBenchmark
{
    /// <summary>
    /// Datenpaket für die thread-sichere Rückmeldung des Simulationsfortschritts an den WPF-UI-Thread via IProgress&lt;T&gt;.
    /// </summary>
    public record SimulationProgress(
        int CurrentStep,
        int TotalSteps,
        double StepDurationMs,
        bool UsedParallel,
        int ThreadCount);

    public partial class MainWindow : Window
    {
        private const int BitmapWidth = 600;
        private const int BitmapHeight = 600;
        private const int ParticleCount = 100_000;
        private const double Dt = 0.002;

        private readonly ParticleField _field;
        private readonly WriteableBitmap _bitmap;
        private readonly uint[] _pixelBuffer;
        private double _baselineSequentialStepMs = 0.0;

        // Aufgabe 1.2: CancellationTokenSource für den kooperativen Not-Aus
        private CancellationTokenSource? _cts;

        public MainWindow()
        {
            InitializeComponent();

            int maxCores = Environment.ProcessorCount;
            SliderThreads.Maximum = Math.Max(2, maxCores * 2);
            SliderThreads.Value = maxCores;
            TxtThreads.Text = maxCores.ToString();
            TxtSubHeader.Text = $"Host-System: {maxCores} logische Prozessorkerne | N = {ParticleCount:N0} Partikel";

            _field = new ParticleField(ParticleCount, seed: 42)
            {
                AttractorX = 500.0,
                AttractorY = 500.0,
                Mu = 120_000.0,
                Epsilon = 5.0
            };

            _bitmap = new WriteableBitmap(BitmapWidth, BitmapHeight, 96, 96, PixelFormats.Bgra32, null);
            _pixelBuffer = new uint[BitmapWidth * BitmapHeight];
            ParticleImage.Source = _bitmap;

            // Einmalige sequentielle Baseline-Messung (Warmup + Referenzzeit T_1)
            ParallelRunner.Warmup(5000, 1);
            var sw = Stopwatch.StartNew();
            _field.StepSequential(Dt);
            sw.Stop();
            _baselineSequentialStepMs = Math.Max(0.1, sw.Elapsed.TotalMilliseconds);

            RenderParticlesToBitmap();
        }

        private void RenderParticlesToBitmap()
        {
            _field.RenderToPixelBuffer(_pixelBuffer, BitmapWidth, BitmapHeight);
            _bitmap.WritePixels(
                new Int32Rect(0, 0, BitmapWidth, BitmapHeight),
                _pixelBuffer,
                BitmapWidth * sizeof(uint),
                0);
        }

        private void SliderThreads_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded || TxtThreads == null) return;
            TxtThreads.Text = ((int)SliderThreads.Value).ToString();
        }

        private void ParticleImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(ParticleImage);
            if (ParticleImage.ActualWidth > 0 && ParticleImage.ActualHeight > 0)
            {
                _field.AttractorX = (pos.X / ParticleImage.ActualWidth) * 1000.0;
                _field.AttractorY = (pos.Y / ParticleImage.ActualHeight) * 1000.0;
                TxtStatus.Text = $"Gravitations-Attraktor verschoben nach ({_field.AttractorX:F0}, {_field.AttractorY:F0}) m.";
                RenderParticlesToBitmap();
            }
        }

        private void BtnResetParticles_Click(object sender, RoutedEventArgs e)
        {
            _field.Initialize(seed: 42);
            _field.AttractorX = 500.0;
            _field.AttractorY = 500.0;
            SimProgressBar.Value = 0;
            RenderParticlesToBitmap();
            TxtStatus.Text = "Partikelfeld auf Ausgangszustand (Seed 42) zurückgesetzt.";
        }

        private async void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            const int totalSteps = 200;
            bool useParallel = ChkUseParallel.IsChecked == true;
            int threads = (int)SliderThreads.Value;

            // Aufgabe 1.1 & 1.2: Schleife im Hintergrund, Fortschritt über IProgress, Not-Aus über CancellationToken
            var cts = new CancellationTokenSource();
            _cts = cts;
            CancellationToken token = cts.Token;

            BtnStart.IsEnabled = false;
            BtnCancel.IsEnabled = true;
            TxtStatus.Text = "Berechnung läuft im Hintergrund...";

            // Progress<T> wird auf dem UI-Thread erzeugt und ruft UpdateUiProgress daher auf dem UI-Thread auf
            IProgress<SimulationProgress> progress = new Progress<SimulationProgress>(p => UpdateUiProgress(p));

            try
            {
                await Task.Run(() =>
                {
                    var sw = new Stopwatch();
                    for (int step = 1; step <= totalSteps; step++)
                    {
                        token.ThrowIfCancellationRequested();

                        sw.Restart();
                        if (useParallel)
                        {
                            _field.StepParallel(Dt, threads, token);
                        }
                        else
                        {
                            _field.StepSequential(Dt, token);
                        }
                        sw.Stop();

                        // nur alle 5 Schritte melden, damit die Message-Queue des UI-Threads nicht geflutet wird
                        if (step % 5 == 0 || step == totalSteps)
                        {
                            progress.Report(new SimulationProgress(step, totalSteps, sw.Elapsed.TotalMilliseconds, useParallel, threads));
                        }
                    }
                }, token);

                TxtStatus.Text = $"Simulation abgeschlossen ({totalSteps} Schritte).";
            }
            catch (OperationCanceledException)
            {
                TxtStatus.Text = "Simulation durch Benutzer (Not-Aus) abgebrochen.";
            }
            finally
            {
                cts.Dispose();
                _cts = null;
                BtnStart.IsEnabled = true;
                BtnCancel.IsEnabled = false;
            }
        }

        private void UpdateUiProgress(SimulationProgress p)
        {
            SimProgressBar.Value = (double)p.CurrentStep / p.TotalSteps * 100.0;
            RenderParticlesToBitmap();

            double fps = 1000.0 / Math.Max(0.01, p.StepDurationMs);
            double speedup = _baselineSequentialStepMs / Math.Max(0.01, p.StepDurationMs);
            double estS = p.UsedParallel ? ParallelRunner.EstimateSerialFraction(speedup, p.ThreadCount) : 1.0;

            TxtStepTime.Text = $"Mittlere Schrittzeit:  {p.StepDurationMs,7:F2} ms/step";
            TxtFps.Text = $"Simulations-Durchsatz: {fps,7:F1} Steps/s (FPS)";
            TxtSpeedup.Text = $"Gemessener Speedup:    {speedup,7:F2} x (vs. 1 Kern)";
            TxtAmdahlS.Text = $"Serieller Anteil s:    {estS * 100.0,7:F2} %";
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // Aufgabe 1.2: kooperativer Abbruch
            _cts?.Cancel();
        }

        private async void BtnRunScaling_Click(object sender, RoutedEventArgs e)
        {
            // Aufgabe 1.3: Skalierungsreihe im Hintergrund, damit das UI reaktionsfähig bleibt
            int maxCores = Environment.ProcessorCount;
            var threadCounts = new List<int>();
            for (int p = 1; p <= maxCores; p *= 2)
            {
                threadCounts.Add(p);
            }
            if (!threadCounts.Contains(maxCores))
            {
                threadCounts.Add(maxCores);
            }

            BtnRunScaling.IsEnabled = false;
            TxtStatus.Text = "Berechne Amdahl-Skalierungsreihe im Hintergrund...";
            try
            {
                var results = await Task.Run(() =>
                    ParallelRunner.RunScalingSeries(ParticleCount, steps: 15, dt: Dt, threadCounts.ToArray()));
                ScalingGrid.ItemsSource = results;
                TxtStatus.Text = $"Skalierungsreihe für {results.Count} Thread-Stufen abgeschlossen.";
            }
            finally
            {
                BtnRunScaling.IsEnabled = true;
            }
        }

        // TODO [Stufe 2 - Track A / Track B]:
        // Track A (Monte-Carlo-Toleranzanalyse mit Parallel.For, ThreadLocal<Random>/Random.Shared & Interlocked) oder
        // Track B (Partikel-Schwarm-Minispiel mit Double-Buffering StateCurrent/StateNext, Random.Shared & Skalierungsreihe)
        // gemäß Aufgabenblatt 06 in der Architektur ergänzen und benchmarken.
    }
}
