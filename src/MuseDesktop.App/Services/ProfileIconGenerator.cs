using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Avalonia.Controls;
using MuseDesktop.Core.Models;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace MuseDesktop.App.Services;

// Renders crisp per-profile and split-workspace taskbar icons:
// Original Muse brand logo centered inside a thin circular badge-colored ring on a transparent background.
public static class ProfileIconGenerator
{
    private static readonly int[] IcoSizes = [16, 24, 32, 48, 64];
    private static readonly Color MuseBrandBlue = Color.FromArgb(255, 88, 166, 255); // #58a6ff

    public static WindowIcon CreateWindowIcon(AccountProfile primary, AccountProfile? secondary = null)
    {
        using var bmp = RenderIconBitmap(primary, secondary, size: 64);
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        return new WindowIcon(new AvaloniaBitmap(ms));
    }

    // Exports a crisp transparent PNG (Muse logo + circular badge-colored ring) for Windows Toast Notifications.
    public static bool TryWriteToastPngFile(string pngPath, AccountProfile primary, AccountProfile? secondary = null, int size = 128)
    {
        try
        {
            var dir = Path.GetDirectoryName(pngPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var tempPath = pngPath + ".tmp";
            using (var bmp = RenderIconBitmap(primary, secondary, Math.Clamp(size, 48, 256)))
            {
                bmp.Save(tempPath, ImageFormat.Png);
            }

            File.Move(tempPath, pngPath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Writes a multi-size PNG-in-ICO file so Windows Taskbar and Pin-to-Taskbar stay sharp at every DPI.
    public static bool TryWriteIcoFile(string icoPath, AccountProfile primary, AccountProfile? secondary = null)
    {
        try
        {
            var dir = Path.GetDirectoryName(icoPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var pngFrames = new List<(int Size, byte[] Data)>(IcoSizes.Length);
            foreach (var size in IcoSizes)
            {
                using var bmp = RenderIconBitmap(primary, secondary, size);
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);
                pngFrames.Add((size, ms.ToArray()));
            }

            var tempPath = icoPath + ".tmp";
            using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new BinaryWriter(fs))
            {
                // ICONDIR header (6 bytes)
                writer.Write((ushort)0); // Reserved
                writer.Write((ushort)1); // Type: ICO
                writer.Write((ushort)pngFrames.Count);

                var dataOffset = 6 + (16 * pngFrames.Count);
                foreach (var (size, data) in pngFrames)
                {
                    writer.Write((byte)(size >= 256 ? 0 : size));
                    writer.Write((byte)(size >= 256 ? 0 : size));
                    writer.Write((byte)0);  // Palette
                    writer.Write((byte)0);  // Reserved
                    writer.Write((ushort)1);  // Color planes
                    writer.Write((ushort)32); // Bits per pixel
                    writer.Write((uint)data.Length);
                    writer.Write((uint)dataOffset);
                    dataOffset += data.Length;
                }

                foreach (var (_, data) in pngFrames)
                    writer.Write(data);
            }

            File.Move(tempPath, icoPath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Bitmap RenderIconBitmap(AccountProfile primary, AccountProfile? secondary, int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        var outerPad = Math.Max(0.8f, size * 0.025f);
        var ringThickness = Math.Max(1.6f, size * 0.082f);
        var ringInset = outerPad + (ringThickness / 2f);
        var ringDiameter = size - (ringInset * 2f);
        var ringRect = new RectangleF(ringInset, ringInset, ringDiameter, ringDiameter);

        var innerDiameter = size - (2f * (outerPad + ringThickness));
        var centerX = size / 2f;
        var centerY = size / 2f;

        if (secondary is null)
        {
            var badgeColor = ParseBadgeColor(primary.AccentColor);
            using (var ringPen = new Pen(badgeColor, ringThickness))
                g.DrawEllipse(ringPen, ringRect);

            var glyphSize = innerDiameter * 0.78f;
            var glyphBox = new RectangleF(
                centerX - (glyphSize / 2f),
                centerY - (glyphSize / 2f),
                glyphSize,
                glyphSize);

            DrawOriginalMuseLogo(g, glyphBox, MuseBrandBlue);
        }
        else
        {
            var leftColor = ParseBadgeColor(primary.AccentColor);
            var rightColor = ParseBadgeColor(secondary.AccentColor);

            // Split circular ring: left half arc = primary badge color, right half arc = secondary badge color
            using (var leftPen = new Pen(leftColor, ringThickness) { StartCap = LineCap.Flat, EndCap = LineCap.Flat })
                g.DrawArc(leftPen, ringRect, startAngle: 94f, sweepAngle: 172f);

            using (var rightPen = new Pen(rightColor, ringThickness) { StartCap = LineCap.Flat, EndCap = LineCap.Flat })
                g.DrawArc(rightPen, ringRect, startAngle: 274f, sweepAngle: 172f);

            var miniSize = innerDiameter * 0.44f;
            var offsetX = innerDiameter * 0.22f;

            var leftBox = new RectangleF(
                (centerX - offsetX) - (miniSize / 2f),
                centerY - (miniSize / 2f),
                miniSize,
                miniSize);
            var rightBox = new RectangleF(
                (centerX + offsetX) - (miniSize / 2f),
                centerY - (miniSize / 2f),
                miniSize,
                miniSize);

            DrawOriginalMuseLogo(g, leftBox, leftColor);
            DrawOriginalMuseLogo(g, rightBox, rightColor);
        }

        return bmp;
    }

    // Reproduces Assets/Icons/muse.svg wave monogram.
    private static void DrawOriginalMuseLogo(Graphics g, RectangleF box, Color color)
    {
        using var path = BuildMusePath(box);
        var strokeWidth = Math.Max(1.5f, box.Width * (2.85f / 24f));

        using var pen = new Pen(color, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawPath(pen, path);
    }

    private static GraphicsPath BuildMusePath(RectangleF box)
    {
        PointF P(float x, float y) => new(
            box.X + (x / 24f * box.Width),
            box.Y + (y / 24f * box.Height));

        var path = new GraphicsPath();
        path.AddBezier(P(1.7f, 10.8f), P(3.1f, 8.5f), P(5.0f, 5.3f), P(6.0f, 5.3f));
        path.AddBezier(P(6.0f, 5.3f), P(6.9f, 5.3f), P(4.0f, 18.7f), P(4.7f, 18.7f));
        path.AddBezier(P(4.7f, 18.7f), P(5.6f, 18.7f), P(10.8f, 6.5f), P(12.2f, 6.5f));
        path.AddBezier(P(12.2f, 6.5f), P(13.2f, 6.5f), P(10.6f, 18.7f), P(11.5f, 18.7f));
        path.AddBezier(P(11.5f, 18.7f), P(12.4f, 18.7f), P(16.8f, 8.9f), P(18.0f, 8.9f));
        path.AddBezier(P(18.0f, 8.9f), P(18.9f, 8.9f), P(17.0f, 18.8f), P(18.0f, 18.8f));
        path.AddBezier(P(18.0f, 18.8f), P(19.1f, 18.8f), P(21.0f, 15.4f), P(22.3f, 13.2f));
        return path;
    }

    private static Color ParseBadgeColor(string? hex)
    {
        var normalized = ProfileColorPalette.NormalizeColor(hex, ServiceId.Muse);
        try
        {
            return ColorTranslator.FromHtml(normalized);
        }
        catch
        {
            return ColorTranslator.FromHtml(ProfileColorPalette.DefaultMuseColor);
        }
    }
}
