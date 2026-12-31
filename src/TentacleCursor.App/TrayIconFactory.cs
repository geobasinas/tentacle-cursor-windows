using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace TentacleCursor.App;

public static class TrayIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateTentacleIcon(bool active, int size = 32)
    {
        size = Math.Clamp(size, 16, 128);
        using var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float cx = size / 2f;
        float cy = size / 2f;
        float pad = size * 0.08f;
        float bgDiam = size - pad * 2f;

        using var bgBrush = new SolidBrush(Color.FromArgb(245, 15, 23, 42));
        g.FillEllipse(bgBrush, pad, pad, bgDiam, bgDiam);

        var accent = active
            ? Color.FromArgb(255, 34, 211, 238)
            : Color.FromArgb(220, 148, 163, 184);

        using var rayPen = new Pen(accent, Math.Max(1.5f, size * 0.075f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        float rayLen = size * 0.36f;
        for (int i = 0; i < 5; i++)
        {
            double angle = (i * 72.0 - 90.0) * Math.PI / 180.0;
            float x2 = cx + (float)(Math.Cos(angle) * rayLen);
            float y2 = cy + (float)(Math.Sin(angle) * rayLen);
            g.DrawLine(rayPen, cx, cy, x2, y2);
        }

        float coreR = size * 0.14f;
        using var coreBrush = new SolidBrush(accent);
        g.FillEllipse(coreBrush, cx - coreR, cy - coreR, coreR * 2f, coreR * 2f);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(hIcon).Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
