using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Bidoof;

internal static class TrayIconFactory
{
    public static Icon CreateIcon(bool enabled)
    {
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Background rounded circle (warm amber/brown when ON, muted gray when OFF)
            Color bgColor = enabled ? Color.FromArgb(255, 198, 125, 62) : Color.FromArgb(255, 105, 105, 112);
            Color borderColor = enabled ? Color.FromArgb(255, 130, 74, 28) : Color.FromArgb(255, 70, 70, 76);

            using (var bgBrush = new SolidBrush(bgColor))
            using (var borderPen = new Pen(borderColor, 2f))
            {
                g.FillEllipse(bgBrush, 2, 2, 28, 28);
                g.DrawEllipse(borderPen, 2, 2, 28, 28);
            }

            // Bell silhouette in white
            Color bellColor = enabled ? Color.White : Color.FromArgb(255, 210, 210, 215);
            using (var bellBrush = new SolidBrush(bellColor))
            {
                // Bell dome
                g.FillPie(bellBrush, 10, 7, 12, 12, 180, 180);
                // Bell body
                g.FillRectangle(bellBrush, 10, 13, 12, 6);
                // Bell rim
                g.FillRectangle(bellBrush, 8, 19, 16, 2.5f);
                // Bell clapper
                g.FillEllipse(bellBrush, 14, 22, 4, 3);
            }

            if (enabled)
            {
                // Bright green active indicator dot at bottom-right
                using var dotBg = new SolidBrush(Color.FromArgb(255, 24, 24, 28));
                using var dotBrush = new SolidBrush(Color.FromArgb(255, 46, 204, 113));
                g.FillEllipse(dotBg, 20, 20, 11, 11);
                g.FillEllipse(dotBrush, 21.5f, 21.5f, 8, 8);
            }
            else
            {
                // Red diagonal slash indicating OFF / muted
                using var slashPen = new Pen(Color.FromArgb(255, 231, 76, 60), 3f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(slashPen, 7, 7, 25, 25);
            }
        }

        return BitmapToIcon(bmp);
    }

    private static Icon BitmapToIcon(Bitmap bmp)
    {
        using var pngStream = new MemoryStream();
        bmp.Save(pngStream, ImageFormat.Png);
        byte[] pngBytes = pngStream.ToArray();

        using var icoStream = new MemoryStream(22 + pngBytes.Length);
        using (var writer = new BinaryWriter(icoStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            // ICONDIR header (6 bytes)
            writer.Write((short)0); // Reserved
            writer.Write((short)1); // Type: 1 = ICO
            writer.Write((short)1); // Image count

            // ICONDIRENTRY (16 bytes)
            writer.Write((byte)bmp.Width);  // Width
            writer.Write((byte)bmp.Height); // Height
            writer.Write((byte)0);          // Color palette
            writer.Write((byte)0);          // Reserved
            writer.Write((short)1);         // Color planes
            writer.Write((short)32);        // Bits per pixel
            writer.Write(pngBytes.Length);  // Image size
            writer.Write(22);               // Offset to PNG data

            // PNG payload
            writer.Write(pngBytes);
        }

        icoStream.Position = 0;
        return new Icon(icoStream);
    }
}
