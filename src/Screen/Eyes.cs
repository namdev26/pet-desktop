using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

// Finds long horizontal edges in a picture of the screen: window tops, chat boxes, toolbars.
// The picture stays in memory and is overwritten by the next one. It is never saved or sent.
public class Eyes
{
    const int Dx = 6, Contrast = 32, MinLength = 160, MaxGap = 3, Apart = 26, StripWidth = 1920, StripHeight = 360;
    int[] px = new int[0];
    long lastPrint;
    List<Ledge> last;
    Bitmap shot;

    public double Pause = 1; // longer rests for a slow computer

    public List<Ledge> Look(Rectangle area, Func<Rectangle[]> cats)
    {
        if (shot == null || shot.Size != area.Size)
        {
            if (shot != null) shot.Dispose();
            shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
        }
        // In strips with a pause after each: a picture of all screens at once makes everything stutter for a moment.
        // Cats move meanwhile, so in each strip hide them where they were before and after it was taken.
        var hidden = new List<Rectangle>();
        using (var g = Graphics.FromImage(shot))
            for (int x = 0; x < area.Width; x += StripWidth)
                for (int y = 0; y < area.Height; y += StripHeight)
                {
                    var strip = new Rectangle(x, y, Math.Min(StripWidth, area.Width - x), Math.Min(StripHeight, area.Height - y));
                    var before = cats();
                    g.CopyFromScreen(area.X + x, area.Y + y, x, y, strip.Size);
                    foreach (var r in before.Concat(cats()))
                    {
                        var part = Rectangle.Intersect(new Rectangle(r.X - area.X, r.Y - area.Y, r.Width, r.Height), strip);
                        if (!part.IsEmpty) hidden.Add(part);
                    }
                    Thread.Sleep((int)(140 * Pause));
                }
        // the same picture has the same edges
        long print = Fingerprint(hidden);
        if (last == null || print != lastPrint) last = Find(shot, hidden.ToArray()).Select(l => new Ledge(l.X1 + area.X, l.X2 + area.X, l.Y + area.Y)).ToList();
        lastPrint = print;
        return last;
    }

    // A number that changes when the picture or the places of the cats do. Every fourth line will do, an edge is long but a window is tall.
    long Fingerprint(List<Rectangle> hidden)
    {
        long sum = 17;
        foreach (var r in hidden) sum = sum * 31 + r.X * 7919 + r.Y;
        var d = shot.LockBits(new Rectangle(0, 0, shot.Width, shot.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        for (int y = 0; y < d.Height; y += 4)
            for (int x = y % 32 * 4; x < d.Stride; x += 128) sum = sum * 31 + Marshal.ReadInt32(d.Scan0, y * d.Stride + x);
        shot.UnlockBits(d);
        return sum;
    }

    public List<Ledge> Find(Bitmap b, Rectangle[] cats)
    {
        int w = b.Width, h = b.Height;
        if (px.Length != w * h) px = new int[w * h];
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        Marshal.Copy(d.Scan0, px, 0, px.Length);
        b.UnlockBits(d);

        var found = new List<Ledge>();
        for (int y = 1; y < h; y++)
        {
            var row = cats.Where(c => y >= c.Top && y <= c.Bottom).ToArray();
            int start = -1, last = 0, seen = 0, hits = 0, gap = 0, sign = 0;
            for (int x = 0; x < w + Dx; x += Dx)
            {
                bool covered = false;
                foreach (var c in row) if (x >= c.Left && x <= c.Right) covered = true;
                if (covered && x < w) continue;
                int diff = x < w ? Light(px[y * w + x]) - Light(px[(y - 1) * w + x]) : 0;
                int s = diff >= Contrast ? 1 : diff <= -Contrast ? -1 : 0;
                if (s != 0 && (start < 0 || s == sign))
                {
                    if (start < 0) { start = x; sign = s; seen = hits = 0; }
                    last = x; seen++; hits++; gap = 0;
                    continue;
                }
                if (start < 0) continue;
                seen++;
                if (++gap <= MaxGap && x < w) continue;
                if (hits >= (seen - gap) * .9) Add(found, row, start, last, y, hits);
                start = -1; gap = 0;
                if (s != 0) { start = last = x; sign = s; seen = hits = 1; }
            }
        }
        return found;
    }

    static void Add(List<Ledge> found, Rectangle[] cats, int x1, int x2, int y, int hits)
    {
        // An edge that runs into a cat goes on to just past its middle: enough to stand on, too little to walk on air.
        foreach (var c in cats)
        {
            int mid = (c.Left + c.Right) / 2, past = (int)Brain.Margin + 2;
            if (x2 < c.Left && c.Left - x2 <= 3 * Dx) x2 = mid + past;
            else if (x1 > c.Right && x1 - c.Right <= 3 * Dx) x1 = mid - past;
        }
        if (x2 - x1 < MinLength || hits * Dx < 60) return;
        foreach (var l in found)
            if (y - l.Y < Apart && Math.Min(l.X2, x2) - Math.Max(l.X1, x1) > (x2 - x1) / 2) return;
        found.Add(new Ledge(x1, x2, y));
    }

    // 0..1020, green counts twice
    static int Light(int p) { return ((p >> 16) & 255) + 2 * ((p >> 8) & 255) + (p & 255); }
}
