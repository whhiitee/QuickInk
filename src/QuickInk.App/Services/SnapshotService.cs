using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using QuickInk.Core.Geometry;

namespace QuickInk.App.Services;

/// <summary>
/// Captures annotated desktop screenshots to clipboard and optionally PNG files.
/// </summary>
public static class SnapshotService
{
    public static string? CaptureMonitor(MonitorBounds monitor, bool saveToPictures)
    {
        using var bitmap = new Bitmap(monitor.WidthPx, monitor.HeightPx, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(monitor.LeftPx, monitor.TopPx, 0, 0, new System.Drawing.Size(monitor.WidthPx, monitor.HeightPx), CopyPixelOperation.SourceCopy | CopyPixelOperation.CaptureBlt);
        }

        // Copy to WPF Clipboard as BitmapSource
        var hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                nint.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            System.Windows.Clipboard.SetImage(source);
        }
        finally
        {
            DeleteObject(hBitmap);
        }

        if (!saveToPictures)
            return null;

        var picturesDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var folder = Path.Combine(picturesDir, "QuickInk");
        Directory.CreateDirectory(folder);
        var filePath = Path.Combine(folder, $"QuickInk_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        bitmap.Save(filePath, ImageFormat.Png);
        return filePath;
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint hObject);
}
