using System.Drawing;
using System.Drawing.Drawing2D;

namespace QuickInk.App.Interop;

/// <summary>
/// Creates crisp tray icons reflecting QuickInk's current state (idle vs active drawing).
/// </summary>
public static class IconFactory
{
    public static Icon CreateTrayIcon(bool isActive)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var bg1 = isActive ? Color.FromArgb(255, 220, 38, 38) : Color.FromArgb(255, 24, 24, 32);
            var bg2 = isActive ? Color.FromArgb(255, 185, 28, 28) : Color.FromArgb(255, 42, 42, 58);

            using var path = new GraphicsPath();
            const float r = 7f;
            path.AddArc(1, 1, r * 2, r * 2, 180, 90);
            path.AddArc(31 - r * 2, 1, r * 2, r * 2, 270, 90);
            path.AddArc(31 - r * 2, 31 - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(1, 31 - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();

            using var bgBrush = new LinearGradientBrush(new PointF(0, 0), new PointF(32, 32), bg1, bg2);
            g.FillPath(bgBrush, path);

            using var borderPen = new Pen(Color.FromArgb(110, 255, 255, 255), 1.2f);
            g.DrawPath(borderPen, path);

            var strokeColor = isActive ? Color.White : Color.FromArgb(255, 239, 68, 68);
            using var strokePen = new Pen(strokeColor, 4.2f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawBezier(strokePen, 7f, 23f, 12f, 12f, 18f, 25f, 24f, 9f);

            var dotColor = isActive ? Color.FromArgb(255, 253, 224, 71) : Color.FromArgb(255, 59, 130, 246);
            using var dotBrush = new SolidBrush(dotColor);
            g.FillEllipse(dotBrush, 20f, 5.5f, 6.5f, 6.5f);
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }
}
