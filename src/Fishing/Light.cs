using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

// Soft light: glows, beams, sparks. Kept brushes, because they are asked for thirty times a second.
static class Light
{
    static readonly Dictionary<long, Brush> kept = new Dictionary<long, Brush>();
    static Color C(uint rgb, double k) { return Color.FromArgb((byte)(255 * Math.Max(0, Math.Min(1, k))), (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }
    static int Level(double k) { return (int)Math.Round(24 * Math.Max(0, Math.Min(1, k))); }
    static Brush Keep(int kind, uint rgb, double k, Func<double, Brush> make)
    {
        int level = Level(k); long key = ((long)kind << 40) | ((long)level << 32) | rgb; Brush b;
        if (!kept.TryGetValue(key, out b)) { b = make(level / 24.0); b.Freeze(); kept[key] = b; }
        return b;
    }
    // A colour that fades. Opacity for a group would do as well, but every one of those is a picture of its own.
    public static Brush Fade(uint rgb, double k) { return Keep(0, rgb, k, q => new SolidColorBrush(C(rgb, q))); }
    // strong in the middle, and it dies away without an edge
    static Brush Soft(uint rgb, double k) { return Keep(1, rgb, k, q => new RadialGradientBrush(new GradientStopCollection { new GradientStop(C(rgb, q), 0), new GradientStop(C(rgb, q * .62), .35), new GradientStop(C(rgb, q * .2), .7), new GradientStop(C(rgb, 0), 1) })); }
    // a disc with a soft rim
    public static Brush Disc(uint inner, uint outer) { return Keep(2, inner ^ outer * 31, 1, q => new RadialGradientBrush(new GradientStopCollection { new GradientStop(C(inner, 1), 0), new GradientStop(C(outer, 1), .8), new GradientStop(C(outer, .85), .88), new GradientStop(C(outer, 0), 1) })); }
    public static Brush Down(uint top, uint low) { return Keep(3, top ^ low * 31, 1, q => new LinearGradientBrush(C(top, 1), C(low, 1), 90)); }
    static Brush Upwards(uint rgb, double k) { return Keep(4, rgb, k, q => new LinearGradientBrush(new GradientStopCollection { new GradientStop(C(rgb, 0), 0), new GradientStop(C(rgb, q * .5), .6), new GradientStop(C(rgb, q), 1) }, new Point(0, 0), new Point(0, 1))); }
    public static Pen Line(uint rgb, double k, double width) { return Palette.Pen(Fade(rgb, k), width); }

    public static void Glow(DrawingContext dc, Point m, double w, double h, uint rgb, double k) { if (k > .02) dc.DrawEllipse(Soft(rgb, k), null, m, w, h); }

    static readonly Dictionary<int, Geometry> wheels = new Dictionary<int, Geometry>();
    // Beams that turn slowly, long and short ones by turns.
    public static void Beams(DrawingContext dc, Point m, double r, int n, double degrees, uint rgb, double k)
    {
        Geometry g;
        if (!wheels.TryGetValue(n, out g))
        {
            var s = new StreamGeometry();
            using (var x = s.Open()) for (int i = 0; i < n; i++)
            {
                double a = i * Math.PI * 2 / n, half = Math.PI / n * (i % 2 == 0 ? .52 : .3), far = i % 2 == 0 ? 1 : .8;
                x.BeginFigure(new Point(), true, true); x.LineTo(new Point(far * Math.Cos(a - half), far * Math.Sin(a - half)), false, false); x.LineTo(new Point(far * Math.Cos(a + half), far * Math.Sin(a + half)), false, false);
            }
            s.Freeze(); wheels[n] = g = s;
        }
        dc.PushTransform(new TranslateTransform(m.X, m.Y)); dc.PushTransform(new RotateTransform(degrees)); dc.PushTransform(new ScaleTransform(r, r));
        dc.DrawGeometry(Soft(rgb, k), null, g);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
    // Light that stands on the water.
    public static void Pillar(DrawingContext dc, double x, double y, double wide, double high, uint rgb, double k)
    {
        var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(x - wide * .55, y), true, true); o.LineTo(new Point(x - wide, y - high), false, false); o.LineTo(new Point(x + wide, y - high), false, false); o.LineTo(new Point(x + wide * .55, y), false, false); }
        g.Freeze(); dc.DrawGeometry(Upwards(rgb, k), null, g);
    }

    static readonly Geometry Glint = Palette.Shape("M0,-10 C.8,-2.4 2.4,-.8 10,0 C2.4,.8 .8,2.4 0,10 C-.8,2.4 -2.4,.8 -10,0 C-2.4,-.8 -.8,-2.4 0,-10Z");
    // A spark with its own light. k: its size, and it glows with it.
    public static void Spark(DrawingContext dc, Point p, double k, uint rgb, double turn = 0)
    {
        if (k < .06) return;
        Glow(dc, p, 13 * k, 13 * k, rgb, .75);
        dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn)); dc.PushTransform(new ScaleTransform(k, k));
        dc.DrawGeometry(Fade(0xFFFFFF, 1), Line(rgb, 1, 1.1), Glint);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
    public static void Bubble(DrawingContext dc, Point p, double r, double k)
    {
        dc.DrawEllipse(Fade(0xBFE8F7, .35 * k), Line(0x5FB3DA, .9 * k, 1.4), p, r, r);
        dc.DrawEllipse(Fade(0xFFFFFF, .95 * k), null, p + new Vector(-r * .36, -r * .38), r * .28, r * .22); dc.DrawEllipse(Fade(0xFFFFFF, .6 * k), null, p + new Vector(r * .38, r * .4), r * .13, r * .13);
    }
    public static double Any(int i) { double x = Math.Sin(i * 12.9898) * 43758.5453; return x - Math.Floor(x); }
    // from thin to thin over a longer middle, 0 to 1 and back
    public static double Swell(double q) { return Math.Pow(Math.Sin(Math.PI * Math.Max(0, Math.Min(1, q))), .7); }

    static readonly Pen Ink = Palette.Pen(Palette.Brush("#7B4030"), 1.4);
    public static void Blossom(DrawingContext dc, Point p, double k, double turn, bool pink = false)
    {
        dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn)); dc.PushTransform(new ScaleTransform(k, k));
        for (int i = 0; i < 5; i++) { dc.PushTransform(new RotateTransform(72 * i)); dc.DrawEllipse(pink ? Down(0xFFD3DE, 0xF98FAE) : Down(0xFFF0A0, 0xFFC93D), Ink, new Point(0, -6), 4.6, 5.6); dc.Pop(); }
        dc.DrawEllipse(Fade(0xE9604F, 1), null, new Point(), 2.6, 2.6);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
    public static void Coin(DrawingContext dc, Point p, double r, double flip)
    {
        dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new ScaleTransform(.25 + .75 * Math.Abs(flip), 1));
        dc.DrawEllipse(Down(0xFFF0A0, 0xF5B53A), Ink, new Point(), r, r); dc.DrawEllipse(null, Line(0xFFF9DC, .9, 1.3), new Point(), r * .68, r * .68); dc.DrawRectangle(Fade(0xC98A2B, 1), null, new Rect(-r * .24, -r * .24, r * .48, r * .48));
        dc.Pop(); dc.Pop();
    }
    public static void Envelope(DrawingContext dc, Point p, double k, double turn)
    {
        dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn)); dc.PushTransform(new ScaleTransform(k, k));
        dc.DrawRoundedRectangle(Down(0xF2503F, 0xC4231F), Ink, new Rect(-11, -15, 22, 30), 3, 3); dc.DrawRoundedRectangle(null, Line(0xFFD35C, .9, 1.2), new Rect(-8.4, -12.4, 16.8, 24.8), 2, 2);
        dc.DrawGeometry(Fade(0xD93A2E, 1), Line(0xFFD35C, 1, 1.4), Palette.Shape("M-11,-13 C-6,-3 6,-3 11,-13")); dc.DrawEllipse(Down(0xFFF0A0, 0xF5B53A), Line(0xB5651D, .8, .9), new Point(0, 3.5), 5, 5);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}
