using System.Drawing;
using System.Drawing.Drawing2D;

namespace TransparentYouTubeChatOverlay;

public static class TrayIconHelper
{
    public static Icon CreateYouTubeChatIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Red rounded rectangle (YouTube style chat bubble)
            using var bgBrush = new SolidBrush(Color.FromArgb(255, 255, 0, 51));
            using var path = CreateRoundedRect(new Rectangle(2, 4, 28, 21), 6);
            g.FillPath(bgBrush, path);

            // Chat bubble tail
            Point[] tail = [new(8, 24), new(14, 24), new(7, 30)];
            g.FillPolygon(bgBrush, tail);

            // White play triangle in center
            Point[] play = [new(13, 10), new(13, 19), new(21, 14)];
            g.FillPolygon(Brushes.White, play);
        }

        IntPtr hIcon = bitmap.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
