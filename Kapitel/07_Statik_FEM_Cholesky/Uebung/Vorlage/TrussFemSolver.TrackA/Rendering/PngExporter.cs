using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TrussFemSolver.TrackA.Rendering
{
    /// <summary>
    /// Speichert einen Bildschirmbereich als PNG (WPF RenderTargetBitmap, kein Zusatzpaket).
    /// Gezeichnet wird über einen VisualBrush, damit Ränder/Position im Fenster das Bild nicht verschieben.
    /// </summary>
    public static class PngExporter
    {
        /// <param name="scale">2 = doppelte Auflösung für den Bericht</param>
        public static void Save(FrameworkElement element, string path, double scale = 2.0)
        {
            double w = element.ActualWidth, h = element.ActualHeight;
            if (w < 1 || h < 1) return;

            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, w, h));
            }

            var bitmap = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(path);
            encoder.Save(stream);
        }
    }
}
