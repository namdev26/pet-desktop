using System;
using System.Windows;
using System.Windows.Media;

// The cloud and its water, in the ink, the flat colours and with the face of the cats. (0, 0) is on the ground in the middle.
static class StormArt
{
    static readonly Brush Ink = Palette.Brush("#7B4030"), Eye = Palette.Brush("#43201A"), Blush = Palette.Solid(Color.FromArgb(170, 255, 150, 150)), Mouth = Palette.Brush("#C8505A");
    static readonly Pen Outline = Palette.Pen(Ink, 4.2), Line = Palette.Pen(Ink, 1.9), Fine = Palette.Pen(Ink, 1.7), Brow = Palette.Pen(Ink, 2.4), Lid = Palette.Pen(Eye, 2.7), Flush = Palette.Pen(Palette.Brush("#EF7F85"), 1.4);
    static readonly Geometry
        Tear = Palette.Shape("M0,-1.9 C.35,-1 1,-.35 1,.25 C1,.9 .55,1.2 0,1.2 C-.55,1.2 -1,.9 -1,.25 C-1,-.35 -.35,-1 0,-1.9Z"),
        Puddle = Palette.Shape("M-1,.05 C-1.02,-.6 -.5,-.95 -.1,-.85 C.3,-1.1 .98,-.7 1,-.02 C1.02,.7 .5,1 .1,.86 C-.35,1.05 -.98,.75 -1,.05Z"),
        Open = Palette.Shape("M-6,8 C-3,9.6 3,9.6 6,8 C5.4,16.5 -5.4,16.5 -6,8Z"), Shut = Palette.Shape("M-5.5,8.5 C-4.5,11.5 -1,11.5 0,8.8 C1,11.5 4.5,11.5 5.5,8.5"),
        Smiles = Palette.Shape("M-22.5,.8 C-20,-7 -12,-7 -9.5,.8 M9.5,.8 C12,-7 20,-7 22.5,.8"), Sleeps = Palette.Shape("M-22.5,-2.5 C-20,4 -12,4 -9.5,-2.5 M9.5,-2.5 C12,4 20,4 22.5,-2.5"), Squeezed = Palette.Shape("M-20.5,-5.5 L-12,-1 L-20.5,3.5 M20.5,-5.5 L12,-1 L20.5,3.5");
    // where each bulge begins, and how far it stands out: uneven, as if drawn by hand. The next one begins where it ends.
    static readonly double[,] Bulges = { { -60, 31, 21, 11 }, { -71, -4, 19, 15 }, { -43, -31, 31, 19 }, { 17, -39, 19, 12 }, { 53, -17, 23, 0 }, { 62, 26, 6, 0 }, { 24, 33, 7, 0 }, { -20, 34, 6, 0 } };
    static readonly uint[] Colors = { 0xFF9AA2, 0xFFC48A, 0xFFE99A, 0xA8E6B0, 0x9CD3F5, 0xC5B3F0 };

    public static void Draw(DrawingContext dc, Storm s)
    {
        double k = 1 / Brain.Size;
        Func<double, double, Point> at = (x, y) => new Point((x - s.Anchor) * k, (y - s.Ground) * k);
        if (s.Rainbow > 0) Bow(dc, s.Rainbow);
        if (s.Pool > .03)
        {
            dc.PushTransform(new MatrixTransform(66 * s.Pool, 0, 0, 10 * s.Pool, 0, 3)); dc.DrawGeometry(Light.Fade(0x8CC8EC, .95), null, Puddle); dc.Pop();
            dc.PushTransform(new MatrixTransform(53 * s.Pool, 0, 0, 6 * s.Pool, -3, 2)); dc.DrawGeometry(Light.Fade(0xC9E9FA, .95), null, Puddle); dc.Pop();
        }
        foreach (var r in s.Rings) { double q = r.Age / .7, w = r.R * (.25 + .75 * q); dc.DrawEllipse(null, Light.Line(0xFFFFFF, .95 * (1 - q), 2.3), new Point((r.X - s.Anchor) * k, 2), w, w * .2); }
        // what is small is drawn in one go each, that is three times as fast
        Together(dc, Far, o => { foreach (var d in s.Drops) if (!d.Fat && d.Strong < .7) Dash(o, at(d.X, d.Y), new Vector(0, -d.Long)); });
        Together(dc, Near, o => { foreach (var d in s.Drops) if (!d.Fat && d.Strong >= .7) Dash(o, at(d.X, d.Y), new Vector(0, -d.Long)); });
        Together(dc, Spray, o => { foreach (var b in s.Bits) if (b.R < 2.7) Dash(o, at(b.X, b.Y), new Vector(b.VX, b.VY) * k * -.008); });
        foreach (var d in s.Drops) if (d.Fat) Water(dc, at(d.X, d.Y), 5.7, 0, 1);
        foreach (var b in s.Bits) if (b.R >= 2.7) Water(dc, at(b.X, b.Y), b.R, Math.Atan2(b.VY, b.VX) * 57.3 - 90, 3 * (1 - b.Age / b.Life));
        if (s.Popped < .38) Puffs(dc, at(s.X, s.Y), s.Popped / .38);
        if (s.Size < .02) return;
        double go = Math.Abs(s.VX * k), hop = s.Hatted ? 0 : go > 80 ? Math.Abs(Math.Sin(s.T * 9)) * 10 * Math.Min(1, go / 260) : 4.5 * Math.Sin(s.T * 2.2), puff = s.Face == Face.Tired ? .06 * Math.Sin(s.T * 9) : .02 * Math.Sin(s.T * 2.6);
        var c = at(s.X, s.Y);
        dc.PushTransform(new MatrixTransform(s.Size * (1 + puff + go * .00027), 0, -s.VX * k * .00033 * s.Size, s.Size * (1 - puff), c.X, c.Y - hop));
        Cloud(dc, s.Face, s.T, s.Wet, s.VX * k * .036);
        dc.Pop();
    }

    static readonly Pen Far = Light.Line(0x5FAEE2, .6, 3), Near = Light.Line(0x5FAEE2, .85, 3.4), Spray = Light.Line(0x74BEEC, .9, 3.4);
    static void Together(DrawingContext dc, Pen pen, Action<StreamGeometryContext> all) { var g = new StreamGeometry(); using (var o = g.Open()) all(o); g.Freeze(); dc.DrawGeometry(null, pen, g); }
    static void Dash(StreamGeometryContext o, Point p, Vector v) { o.BeginFigure(p, false, false); o.LineTo(p + v, true, false); }

    static readonly Geometry Puff = Palette.Shape("M-8,6 C-15,6 -15,-3 -8,-4 C-7,-12 5,-12 7,-5 C14,-5 15,5 8,6 C4,9 -4,9 -8,6Z");
    static readonly Brush PuffWhite = Palette.Brush("#FFFDF8");
    // Little clouds that fly off to all sides when it pops up.
    static void Puffs(DrawingContext dc, Point m, double q)
    {
        for (int i = 0; i < 6; i++)
        {
            double a = i * Math.PI / 3 + .4, far = 52 + 46 * Math.Sqrt(q) + 7 * (i % 2), k = (1.15 - .3 * (i % 3)) * (1 - q * q);
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, m.X + far * Math.Cos(a), m.Y + far * .62 * Math.Sin(a)));
            dc.DrawGeometry(PuffWhite, Line, Puff); dc.Pop();
        }
    }

    static void Water(DrawingContext dc, Point p, double r, double turn, double k)
    {
        dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn)); dc.PushTransform(new ScaleTransform(r, r));
        dc.DrawGeometry(Light.Fade(0x74BEEC, k), null, Tear); if (r > 2.7) dc.DrawEllipse(Light.Fade(0xFFFFFF, .9 * k), null, new Point(-.32, .05), .24, .34);
        dc.Pop(); dc.Pop(); dc.Pop();
    }

    // Grows from left to right, and goes the same way back.
    static void Bow(DrawingContext dc, double q)
    {
        double end = Math.PI * (1 - Math.Min(.9999, q));
        for (int i = 0; i < Colors.Length; i++)
        {
            double r = 192 - i * 6.2; var g = new StreamGeometry();
            using (var o = g.Open()) { o.BeginFigure(new Point(-r, 0), false, false); o.ArcTo(new Point(r * Math.Cos(end), -r * Math.Sin(end)), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false); }
            g.Freeze(); dc.DrawGeometry(null, Light.Line(Colors[i], .8 * Math.Min(1, q * 3), 7.7), g);
        }
    }

    static Color Mix(uint a, uint b, double k) { Func<int, byte> c = s => (byte)((a >> s & 255) + ((int)(b >> s & 255) - (int)(a >> s & 255)) * k); return Color.FromRgb(c(16), c(8), c(0)); }

    // wet: 1 dark with rain, 0 empty and white. lean: where it looks.
    public static void Cloud(DrawingContext dc, Face face, double t, double wet, double lean)
    {
        int n = Bulges.GetLength(0), beat = (int)(t * 7); // the line trembles a little, seven times a second, like in a film drawn by hand
        Func<int, Point> at = i => { i %= n; return new Point(Bulges[i, 0] + .55 * Math.Sin(beat * 12.9 + i * 78.2), Bulges[i, 1] + .55 * Math.Sin(beat * 4.1 + i * 37.7)); };
        StreamGeometry body = new StreamGeometry(), lines = new StreamGeometry();
        using (var o = body.Open()) using (var l = lines.Open())
        {
            o.BeginFigure(at(0), true, true);
            for (int i = 0; i < n; i++)
            {
                Point p = at(i), q = at(i + 1); var d = q - p; d.Normalize(); var up = new Vector(d.Y, -d.X);
                double b = Bulges[i, 2] * (1 + .07 * Math.Sin(t * 1.9 + i * 2.1)), hook = Bulges[i, 3];
                Point a1 = p + up * b * 1.33 - d * b * .42, a2 = q + up * b * 1.33 + d * b * .34;
                o.BezierTo(a1, a2, q, true, true);
                l.BeginFigure(p, false, false); l.BezierTo(a1, a2, q, true, true);
                if (hook == 0) continue;
                var v = q - a2; v.Normalize(); // the pen goes on into the cloud for a bit
                l.QuadraticBezierTo(q + v * hook * .6, q + v * hook * .85 + new Vector(-v.Y, v.X) * hook * .5, true, true);
            }
        }
        body.Freeze(); lines.Freeze();
        Brush fill = Palette.Solid(Mix(0xFFFDF8, 0xC3C5D6, wet)), low = Palette.Solid(Mix(0xE9E4EA, 0xA2A4BC, wet)), top = Palette.Solid(Mix(0xFFFDF8, 0xD5D7E4, wet));
        dc.DrawGeometry(low, Outline, body);
        dc.PushClip(body); // flat patches with the edge of the cloud itself
        foreach (var m in new[] { new Matrix(1.02, 0, 0, .98, -5, -12), new Matrix(1.05, 0, 0, 1, 3, -19), new Matrix(.8, 0, 0, .72, -12, -27), new Matrix(.8, 0, 0, .72, -7, -37) })
        { dc.PushTransform(new MatrixTransform(m)); dc.DrawGeometry(m.M11 < 1 ? top : fill, null, body); dc.Pop(); }
        dc.Pop();
        dc.DrawGeometry(null, Line, lines);

        dc.PushTransform(new TranslateTransform(-4 + Math.Max(-9, Math.Min(9, lean)), 7));
        double blink = t % 3.7 < .2 ? Math.Abs(Math.Cos(t % 3.7 / .2 * Math.PI)) : 1;
        foreach (int side in new[] { -1, 1 })
        {
            double x = 16 * side, cheek = 25.9 * side;
            dc.DrawEllipse(Blush, null, new Point(cheek, 8.5), 7.5, 5); foreach (double d in new[] { -2.5, 1.5 }) dc.DrawLine(Flush, new Point(cheek + d + 1, 6.8), new Point(cheek + d - .6, 10));
            if (face != Face.Hunting && face != Face.Calm) continue;
            dc.DrawEllipse(Eye, null, new Point(x, -1), 6, 6.8 * blink); dc.DrawEllipse(Brushes.White, null, new Point(x - 1.6, -3.9), 2.2, 2.2 * blink); dc.DrawEllipse(Brushes.White, null, new Point(x + 2.2, 1.7), 1.1, 1.1 * blink);
            if (face == Face.Hunting) dc.DrawLine(Brow, new Point(x + 5.5 * side, -14), new Point(x - 4.5 * side, -11)); // up to mischief
        }
        if (face == Face.Glad) dc.DrawGeometry(null, Lid, Smiles); else if (face == Face.Asleep) dc.DrawGeometry(null, Lid, Sleeps); else if (face == Face.Tired) dc.DrawGeometry(null, Lid, Squeezed);
        if (face == Face.Tired) dc.DrawEllipse(Mouth, Fine, new Point(0, 11), 4.4, 4.2 + 1.6 * Math.Sin(t * 9));
        else if (face == Face.Glad || face == Face.Hunting) dc.DrawGeometry(Mouth, Fine, Open);
        else dc.DrawGeometry(null, Fine, Shut);
        dc.Pop();
    }
}
