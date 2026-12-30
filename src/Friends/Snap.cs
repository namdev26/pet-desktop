using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A picture for a friend: out of the clipboard or a file, and small enough for the server.
public static class Snap
{
    public const int Most = 500 << 10;
    public static readonly string[] Endings = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" };

    // What was copied: a screenshot, a picture from a page, or a picture file. Null when it is something else, words above all.
    public static BitmapSource From(IDataObject d)
    {
        if (d == null || d.GetDataPresent(DataFormats.UnicodeText)) return null; // Excel and Word add a picture of the text
        var files = d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null;
        if (files != null)
        {
            var one = files.FirstOrDefault(f => Endings.Contains(Path.GetExtension(f).ToLowerInvariant()));
            return one == null ? null : Read(File.ReadAllBytes(one));
        }
        var png = d.GetDataPresent("PNG") ? d.GetData("PNG") as Stream : null;
        if (png != null) using (var m = new MemoryStream()) { png.Position = 0; png.CopyTo(m); return Read(m.ToArray()); }
        var b = d.GetDataPresent(DataFormats.Bitmap) ? d.GetData(DataFormats.Bitmap) as BitmapSource : null;
        return b == null ? null : new FormatConvertedBitmap(b, PixelFormats.Bgr24, null, 0); // screenshots often come with an empty alpha, that would be an empty picture
    }

    public static BitmapSource Read(byte[] file)
    {
        var f = BitmapDecoder.Create(new MemoryStream(file), BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
        // phones store the picture lying down and note how to turn it
        var about = f.Metadata as BitmapMetadata; object turn = null;
        try { if (about != null) turn = about.GetQuery("/app1/ifd/{ushort=274}"); } catch (NotSupportedException) { } // not a jpeg
        int angle = !(turn is ushort) ? 0 : (ushort)turn == 3 ? 180 : (ushort)turn == 6 ? 90 : (ushort)turn == 8 ? 270 : 0;
        BitmapSource b = angle == 0 ? (BitmapSource)f : new TransformedBitmap(f, new RotateTransform(angle));
        b.Freeze();
        return b;
    }

    // JPEG of at most Most bytes. The area is what is limited, so a long page stays wide enough to read.
    public static byte[] Pack(BitmapSource b)
    {
        for (double area = 2400000; ; area *= .6)
        {
            double z = Math.Min(1, Math.Sqrt(area / ((double)b.PixelWidth * b.PixelHeight)));
            int w = Math.Max(1, (int)(b.PixelWidth * z)), h = Math.Max(1, (int)(b.PixelHeight * z));
            var small = Fit(b, w, h, 96);
            foreach (int quality in new[] { 90, 78, 65 })
            {
                var e = new JpegBitmapEncoder { QualityLevel = quality }; e.Frames.Add(BitmapFrame.Create(small));
                using (var m = new MemoryStream()) { e.Save(m); if (m.Length <= Most) return m.ToArray(); }
            }
        }
    }

    static BitmapSource Fit(BitmapSource b, int w, int h, double dpi)
    {
        var size = new Rect(0, 0, w * 96 / dpi, h * 96 / dpi);
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
        using (var dc = v.RenderOpen()) { dc.DrawRectangle(Brushes.White, null, size); dc.DrawImage(b, size); } // JPEG knows nothing see-through
        var small = new RenderTargetBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32); small.Render(v); small.Freeze();
        return small;
    }
    // For a cat to hold up: at most 210 by 160 on the screen, whatever the scale of that is.
    public static BitmapSource Print(BitmapSource b, double scale)
    {
        double z = Math.Min(1 / scale, Math.Min(210.0 / b.PixelWidth, 160.0 / b.PixelHeight)) * scale;
        return Fit(b, Math.Max(1, (int)(b.PixelWidth * z)), Math.Max(1, (int)(b.PixelHeight * z)), 96 * scale);
    }

    // What reading, decoding or the clipboard throws when the picture is no good or somebody else is at it.
    public static bool Bad(Exception e)
    {
        return e is IOException || e is UnauthorizedAccessException || e is NotSupportedException || e is FormatException || e is ArgumentException || e is OverflowException || e is InvalidOperationException || e is System.Runtime.InteropServices.ExternalException || e is OutOfMemoryException;
    }
}
