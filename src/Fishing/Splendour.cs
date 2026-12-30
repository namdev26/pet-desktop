using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

// What a rare fish does to the pond, each in its own way. Drawn with the pond, so friends see it at each other's as well.
static class Splendour
{
    static readonly Pen Ink = Palette.Pen(Palette.Brush("#7B4030"), 1.5);
    static uint Tone(Species s) { return s.Extra == "angry" ? 0xFF5A45u : s.Mark == "wifi" ? 0x45D6CFu : s.Extra == "glow" ? 0xFFF0A0u : s.Mark == "swirl" ? 0xF2B872u : 0xFFC93Du; }

    // Something precious is on the hook: light stands on the water, and sparks come up in it.
    public static void Below(DrawingContext dc, Species s, double x, double t)
    {
        bool legend = s.Rank == Rank.Legend; uint tone = Tone(s); double beat = .8 + .2 * Math.Sin(t * 6);
        Light.Pillar(dc, x, 199, legend ? 40 : 30, legend ? 150 : 104, tone, .75 * beat); Light.Pillar(dc, x, 199, legend ? 20 : 14, legend ? 170 : 120, 0xFFFFFF, .7 * beat);
        Light.Glow(dc, new Point(x, 198), legend ? 78 : 62, 24, tone, beat);
        for (int i = 0; i < 2; i++) { double q = (t * .8 + i * .5) % 1; dc.DrawEllipse(null, Light.Line(0xFFFFFF, 1 - q, 2.2), new Point(x, 199), 10 + 44 * q, 2.6 + 9 * q); }
        for (int i = 0; i < (legend ? 15 : 10); i++) { double q = (t * (.45 + .3 * Light.Any(i)) + Light.Any(i + 5)) % 1; Light.Spark(dc, new Point(x + (Light.Any(i + 11) - .5) * (44 + 34 * q), 198 - (legend ? 150 : 104) * q), (.4 + .5 * Light.Any(i + 30)) * Light.Swell(q), i % 3 == 0 ? 0xFFFFFF : tone, t * 50 + i * 40); }
    }

    // How far a furious one shakes the line.
    public static Vector Shake(Species s, double since) { return s.Extra != "angry" ? new Vector() : new Vector(2.4 * Math.Sin(since * 47), 1.4 * Math.Sin(since * 61)); }

    // Behind the cat and the fish that has been landed, m is the middle of the fish.
    public static void Behind(DrawingContext dc, Species s, Point m, double since, double t)
    {
        double grow = 1 - Math.Pow(1 - Math.Min(1, since * 1.7), 3), k = Math.Min(1, Math.Max(0, (8.8 - since) * 1.6)); uint tone = Tone(s);
        if (k <= 0) return;
        Light.Glow(dc, m, 104 * grow, 98 * grow, tone, .85 * k);
        if (s.Extra == "angry") Flames(dc, m, grow * k, t);
        else if (s.Extra == "glow") Night(dc, m, grow * k, t);
        else if (s.Mark == "wifi") Signal(dc, m, grow, k, t);
        else if (s.Mark == "swirl") Coffee(dc, m, grow, k, t);
        else if (s.Mark == "coins") { Light.Beams(dc, m, 116 * grow, 16, t * 16, 0xFFD24A, .95 * k); Light.Beams(dc, m, 88 * grow, 12, -t * 12, 0xFF7A5C, .6 * k); Light.Glow(dc, m, 50 * grow, 54 * grow, 0xFFFFFF, .85 * k); for (int i = 0; i < 9; i++) { double w = i * .698 + t * .55, r = (62 + 9 * Math.Sin(t * 1.8 + i * 2)) * grow; var p = m + new Vector(r * Math.Cos(w), r * .96 * Math.Sin(w)); if (i % 3 == 2) Light.Coin(dc, p, 6.4 * k, Math.Cos(t * 4 + i)); else Light.Blossom(dc, p, (.85 + .25 * Light.Any(i)) * k, t * 40 + i * 50, i % 3 == 1); } }
        else Sunset(dc, m, grow * k, t);
        // it breaks out of the water: a wave of light and a crown of drops
        if (since < 1.1)
        {
            double q = since / 1.1, wide = 1 - Math.Pow(1 - q, 3);
            dc.DrawEllipse(null, Light.Line(0xFFFFFF, 1 - q, 7 * (1 - q) + 1), m, 24 + 84 * wide, 24 + 80 * wide); dc.DrawEllipse(null, Light.Line(tone, 1 - q, 4 * (1 - q) + 1), m, 14 + 78 * wide, 14 + 74 * wide);
            for (int i = 0; i < 16; i++) { double w = i * Math.PI / 8 + .2, r = 20 + (54 + 34 * Light.Any(i)) * wide; Light.Spark(dc, m + new Vector(r * Math.Cos(w), r * Math.Sin(w) + 30 * q * q), (1 - q) * (.6 + .5 * Light.Any(i + 4)), tone, i * 20 + 90 * q); }
        }
        for (int i = 0; i < 10; i++) { double q = (t * (.35 + .25 * Light.Any(i + 70)) + Light.Any(i + 50)) % 1, w = i * 2.4; Light.Spark(dc, m + new Vector((40 + 46 * Light.Any(i + 3)) * Math.Cos(w), (40 + 42 * Light.Any(i + 3)) * Math.Sin(w) - 16 * q) * grow, (.45 + .5 * Light.Any(i + 90)) * Light.Swell(q) * k, i % 2 == 0 ? 0xFFFFFF : tone, t * 30 + i * 36); }
    }

    // The deadline burns.
    static void Flames(DrawingContext dc, Point m, double k, double t)
    {
        Light.Beams(dc, m, 104 * k, 12, t * 30, 0xFF7A3D, .35 + .35 * Math.Max(0, Math.Sin(t * 8)));
        uint[] tones = { 0xE23B2E, 0xFF7F32, 0xFFC93D, 0xFFF3B8 };
        for (int layer = 0; layer < 4; layer++) for (int i = -3; i <= 3; i++)
        {
            double size = (1 - layer * .22) * k, flick = .84 + .16 * Math.Sin(t * (9 + i % 2 * 2) + i * 1.9 + layer), x = m.X + i * 15 * (1 - layer * .06), low = m.Y + 52 - layer * 2, high = (112 - 15 * Math.Abs(i)) * size * flick, w = 17 * size, lean = 7 * Math.Sin(t * 5 + i + layer * .4);
            if (Math.Abs(i) == 3 && layer == 3) continue;
            var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(x + lean, low - high), true, true); o.BezierTo(new Point(x + lean * .4 + w * .5, low - high * .62), new Point(x + w * 1.15, low - high * .38), new Point(x + w * .7, low - high * .1), false, false); o.QuadraticBezierTo(new Point(x, low + 7 * size), new Point(x - w * .7, low - high * .1), false, false); o.BezierTo(new Point(x - w * 1.15, low - high * .38), new Point(x + lean * .4 - w * .5, low - high * .62), new Point(x + lean, low - high), false, false); }
            g.Freeze(); dc.DrawGeometry(Light.Fade(tones[layer], layer == 0 ? .85 : .9), null, g);
        }
        for (int i = 0; i < 12; i++) { double q = (t * (.6 + .5 * Light.Any(i)) + Light.Any(i + 8)) % 1; dc.DrawEllipse(Light.Fade(i % 2 == 0 ? 0xFFB347u : 0xFF6A3Du, (1 - q) * k), null, new Point(m.X + (Light.Any(i + 15) - .5) * 104 + 7 * Math.Sin(t * 4 + i), m.Y + 34 - 118 * q), 2.6 * (1 - q * .5), 2.6 * (1 - q * .5)); } // embers
    }

    // A piece of the night, with the full moon in it.
    static void Night(DrawingContext dc, Point m, double k, double t)
    {
        if (k < .05) return;
        dc.PushTransform(new MatrixTransform(k, 0, 0, k, m.X, m.Y));
        dc.DrawEllipse(Light.Disc(0x4A57A8, 0x262B5E), null, new Point(), 86, 82);
        Light.Glow(dc, new Point(6, -4), 76, 76, 0xFFF3B8, .75);
        dc.DrawEllipse(Light.Down(0xFFFDE8, 0xFFE58F), null, new Point(6, -4), 43, 43);
        foreach (var c in new[] { new Point(-12, -22), new Point(32, 8), new Point(24, -28), new Point(-18, 16) }) dc.DrawEllipse(Light.Fade(0xF3D27A, .55), null, c, 6 + c.X % 5 * .4, 5);
        for (int i = 0; i < 15; i++) { double w = i * 2.4, r = 52 + 26 * Light.Any(i); Light.Spark(dc, new Point(r * Math.Cos(w), r * .94 * Math.Sin(w)), .22 + .42 * Math.Abs(Math.Sin(t * (.8 + Light.Any(i + 9)) + i)), 0xFFF3B8, i * 17); }
        double fall = t * .37 % 1; if (fall < .35) { double q = fall / .35; var p = new Point(-52 + 84 * q, -56 + 34 * q); dc.DrawLine(Light.Line(0xFFFFFF, .8 * (1 - q), 2.2), p - new Vector(26, 10.5), p); Light.Spark(dc, p, .5 * (1 - q), 0xFFFFFF); } // one falls
        foreach (int i in new[] { -1, 1 }) for (int j = 0; j < 3; j++) dc.DrawEllipse(Light.Fade(0xDDE3FF, .5), null, new Point(i * 50 + (j - 1) * 14 + 5 * Math.Sin(t * .6 + i), 44 - (j == 1 ? 5 : 0) + 6 * i), 15, 8); // thin clouds
        dc.Pop();
    }

    static readonly Geometry Bow = Palette.Shape("M-1,0 A1,1 0 0 1 1,0");
    static void Signal(DrawingContext dc, Point m, double grow, double k, double t)
    {
        for (int i = 0; i < 4; i++) { double q = (t * .5 + i * .25) % 1, r = (22 + 80 * q) * grow; dc.DrawEllipse(null, Light.Line(0x1FB5B0, (1 - q) * k, 5.5 - 3 * q), m, r, r * .96); dc.DrawEllipse(null, Light.Line(0xE8FFFD, (1 - q) * k, 2), m, r - 2, r * .96 - 2); }
        Light.Glow(dc, m, 46 * grow, 48 * grow, 0xFFFFFF, .9 * k);
        for (int i = 0; i < 18; i++) { double q = (t * (.4 + .3 * Light.Any(i)) + Light.Any(i + 3)) % 1, w = i * 2.4, r = (28 + 78 * q) * grow, z = (3 + 3.5 * Light.Any(i + 6)) * Light.Swell(q); var p = m + new Vector(r * Math.Cos(w), r * .94 * Math.Sin(w)); dc.DrawRoundedRectangle(Light.Fade(i % 3 == 0 ? 0xFFFFFFu : i % 3 == 1 ? 0x4FE0D8u : 0x7CB8FFu, k), Light.Line(0x1FA5A0, .8 * k, .9), new Rect(p.X - z, p.Y - z, z * 2, z * 2), 1.4, 1.4); } // bits
        for (int i = 0; i < 4; i++) { double up = Math.Max(0, Math.Sin(t * 3 - i * .55)); dc.DrawRoundedRectangle(Light.Down(0x8FF5EE, 0x1FB5B0), Ink, new Rect(m.X + 50 + i * 8.5, m.Y - 46 - 5 - i * 6.5 - 3 * up, 6, 5 + i * 6.5 + 3 * up), 1.6, 1.6); } // full bars
    }

    static readonly Geometry Heart = Palette.Shape("M0,7 C-11,-1 -8,-9 -3,-8 C-1,-7.6 0,-6 0,-5 C0,-6 1,-7.6 3,-8 C8,-9 11,-1 0,7Z");
    static void Coffee(DrawingContext dc, Point m, double grow, double k, double t)
    {
        Light.Beams(dc, m, 100 * grow, 12, t * 9, 0xFFE3B0, .75 * k); Light.Glow(dc, m, 56 * grow, 58 * grow, 0xFFF7E6, .95 * k);
        for (int i = 0; i < 5; i++) // soft steam, and a heart now and then
        {
            double x = m.X + (i - 2) * 19;
            for (int j = 0; j < 8; j++) { double q = (t * .32 + j / 8.0 + i * .09) % 1; Light.Glow(dc, new Point(x + 9 * Math.Sin(q * 6 + t * 1.2 + i), m.Y - 4 - 88 * q * grow), 8 + 9 * q, 9 + 9 * q, 0xFFFFFF, .85 * Light.Swell(q) * k); }
        }
        for (int i = 0; i < 4; i++) { double q = (t * .3 + i * .25) % 1, z = (.7 + .4 * Light.Any(i)) * Light.Swell(q) * k; if (z < .05) continue; dc.PushTransform(new MatrixTransform(z, 0, 0, z, m.X + (Light.Any(i + 2) - .5) * 92 + 6 * Math.Sin(t * 2 + i), m.Y - 8 - 76 * q)); dc.DrawGeometry(Light.Down(0xFFB9C4, 0xF0788E), Ink, Heart); dc.Pop(); }
        for (int i = 0; i < 7; i++) { double w = i * .898 + t * .6; var p = m + new Vector(68 * Math.Cos(w), 58 * Math.Sin(w)) * grow; dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(t * 50 + i * 60)); dc.PushTransform(new ScaleTransform(k, k)); dc.DrawEllipse(Light.Down(0xA86B45, 0x6B3E26), Ink, new Point(), 5.4, 7.6); dc.DrawGeometry(null, Light.Line(0x4A2818, 1, 1.5), Palette.Shape("M0,-6.5 C-3,-2 3,2 0,6.5")); dc.Pop(); dc.Pop(); dc.Pop(); } // beans
    }

    // It is Friday: the sun goes down behind it.
    static void Sunset(DrawingContext dc, Point m, double k, double t)
    {
        if (k < .05) return;
        dc.PushTransform(new MatrixTransform(k, 0, 0, k, m.X, m.Y));
        Light.Beams(dc, new Point(), 118, 18, t * 13, 0xFFB03A, .95); Light.Beams(dc, new Point(), 92, 12, -t * 9, 0xFF6F8E, .6);
        dc.DrawEllipse(Light.Down(0xFFE98A, 0xFF7A5C), null, new Point(), 48, 48);
        for (int i = 0; i < 4; i++) { double y = 12 + i * 10 + 1.5 * Math.Sin(t * 2 + i), half = Math.Sqrt(Math.Max(0, 48 * 48 - y * y)); dc.DrawLine(Light.Line(0xFFD9A0, .9, 2 + i * .9), new Point(-half + 3, y), new Point(half - 3, y)); }
        foreach (int side in new[] { -1, 1 }) for (int j = 0; j < 3; j++) dc.DrawEllipse(Light.Fade(j == 1 ? 0xFFFFFFu : 0xFFE4E0u, .95), null, new Point(side * 58 + (j - 1) * 13 + 4 * Math.Sin(t * .8 + side), 30 - (j == 1 ? 6 : 0)), 13, 9);
        string[] colors = { "#FF6B6B", "#FFD35C", "#6FCF97", "#56B8F2", "#C58CF2" };
        for (int i = 0; i < 16; i++) { double q = (t * (.35 + .25 * Light.Any(i)) + Light.Any(i + 2)) % 1; dc.PushTransform(new TranslateTransform((Light.Any(i + 31) - .5) * 176 + 6 * Math.Sin(t * 3 + i), -88 + 160 * q)); dc.PushTransform(new RotateTransform(t * 120 + i * 47)); double z = Light.Swell(q); dc.DrawRoundedRectangle(Palette.Brush(colors[i % 5]), null, new Rect(-2.6 * z, -4.4 * z, 5.2 * z, 8.8 * z), 1, 1); dc.Pop(); dc.Pop(); }
        dc.Pop();
    }
}

// One like that comes once a week: fireworks over the pond, and what it brings rains down.
class Party : Overlay
{
    const double W = 620, H = 430, Length = 7.5;
    static Party now;
    readonly bool money; readonly double size = Brain.Size; double t;

    public static void Begin(Point at, Species s) { if (now != null) now.Close(); now = new Party(at, s); now.Show(); now.Raise(); }
    public static void Tick(double dt, bool seen)
    {
        if (now == null) return;
        now.t += dt;
        if (!seen || now.t > Length) { now.Close(); now = null; return; }
        if (Program.Due(true, 2)) now.Redraw();
    }
    public static IEnumerable<Overlay> Windows { get { return now != null ? new Overlay[] { now } : new Overlay[0]; } }

    Party(Point at, Species s) : base(true)
    {
        money = s.Mark == "coins"; SetSize(W * size, H * size);
        MoveTo(at.X - W * size / 2, at.Y - (H - 20) * size); Redraw();
    }
    protected override void Render(DrawingContext dc) { dc.PushTransform(new ScaleTransform(size, size)); Draw(dc, money, t); dc.Pop(); }

    static readonly uint[] Tones = { 0xFF5F6D, 0xFFC93D, 0x4FCF8C, 0x45B4FF, 0xB97CFF, 0xFF8A4C };

    public static void Draw(DrawingContext dc, bool money, double t)
    {
        double end = Math.Min(1, Math.Max(0, (Length - t) * 1.2));
        Light.Glow(dc, new Point(W / 2, H - 20), 300, 96, 0xFFD97A, .6 * end * Math.Min(1, t * 2)); // the pond lights up
        for (int b = 0; b < 13; b++)
        {
            double q = (t - .55 - b * .4) / 1.7; if (q < -.32 || q > 1) continue;
            var at = new Point(80 + 460 * Light.Any(b + 3), 70 + 118 * Light.Any(b + 40)); uint tone = Tones[b % Tones.Length], other = Tones[(b + 2) % Tones.Length];
            if (q < 0)
            {
                // on its way up, with a tail of sparks
                double up = 1 + q / .32, y = H - 30 + (at.Y - H + 30) * (1 - (1 - up) * (1 - up));
                for (int i = 0; i < 9; i++) dc.DrawEllipse(Light.Fade(i < 3 ? 0xFFF3C4u : tone, .9 - i * .1), null, new Point(at.X + 2 * Math.Sin(i * 2 + t * 30), y + i * 8), 4 - i * .36, 5 - i * .4);
                Light.Glow(dc, new Point(at.X, y), 18, 18, 0xFFE9A8, .9); continue;
            }
            double fade = 1 - q * q, size = b % 3 == 0 ? 104 : 84;
            Light.Glow(dc, at, 120, 120, tone, .75 * Math.Pow(1 - q, 2)); if (q < .16) Light.Glow(dc, at, 46, 46, 0xFFFFFF, 1 - q / .16);
            // all of a ring in one shape: they draw a line and sink
            for (int ring = 0; ring < 3; ring++)
            {
                int n = 26 - ring * 7; uint c = ring == 1 ? other : ring == 2 ? 0xFFF3C4u : tone; var heads = new StreamGeometry(); var tails = new[] { new StreamGeometry(), new StreamGeometry() };
                using (var head = heads.Open()) using (var close = tails[0].Open()) using (var far = tails[1].Open()) for (int i = 0; i < n; i++)
                {
                    double w = i * Math.PI * 2 / n + ring * .3 + b, r = size * (1 - ring * .3) * (.92 + .16 * Light.Any(i + b * 31)); var d = new Vector(Math.Cos(w), Math.Sin(w));
                    Func<double, Point> then = s => { s = Math.Max(0, s); return at + d * r * (1 - Math.Pow(1 - s, 3.4)) + new Vector(0, 40 * s * s); };
                    Point p = then(q), a1 = then(q - .08), a2 = then(q - .19);
                    head.BeginFigure(p, false, false); head.LineTo(p + new Vector(.1, 0), true, false); close.BeginFigure(a1, false, false); close.LineTo(p, true, false); far.BeginFigure(a2, false, false); far.LineTo(a1, true, false);
                    if (ring == 0 && q > .45 && (i + (int)(t * 14)) % 5 == 0) Light.Spark(dc, p, .7 * fade, c, i * 25);
                }
                heads.Freeze(); tails[0].Freeze(); tails[1].Freeze();
                dc.DrawGeometry(null, Light.Line(c, fade * .35, 2.6), tails[1]); dc.DrawGeometry(null, Light.Line(c, fade * .75, 4.2), tails[0]); dc.DrawGeometry(null, Light.Line(c, fade, 6.6), heads); dc.DrawGeometry(null, Light.Line(0xFFFFFF, fade * .8, 2.4), heads);
            }
        }
        for (int i = 0; i < 46; i++)
        {
            double q = (t - 3 * Light.Any(i)) / (3 + 1.5 * Light.Any(i + 90)); if (q < 0 || q > 1) continue;
            var p = new Point(24 + 572 * Light.Any(i + 200) + 18 * Math.Sin(t * 2 + i), -20 + (H - 6) * q); double k = Math.Min(1, (1 - q) * 7), flip = Math.Cos(t * (3 + 2 * Light.Any(i + 7)) + i), turn = 26 * Math.Sin(t * 1.8 + i);
            if (k < .05) continue;
            if (money) { if (i % 4 == 0) Light.Coin(dc, p, 9 * k, flip); else if (i % 4 == 1) Light.Blossom(dc, p, 1.15 * k, t * 70 + i * 40, i % 8 == 1); else Light.Envelope(dc, p, (1 + .2 * Light.Any(i + 5)) * k, turn); continue; }
            uint tone = Tones[i % Tones.Length];
            dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn * 2)); dc.PushTransform(new ScaleTransform(k, k * (i % 4 == 0 ? 1 : .25 + .75 * Math.Abs(flip))));
            if (i % 4 == 0) dc.DrawGeometry(null, Light.Line(tone, 1, 3.4), Palette.Shape("M0,-17 C10,-14 -10,-8 0,-5 C10,-2 -10,4 0,7 C10,10 -5,14 0,18")); // a paper streamer
            else dc.DrawRoundedRectangle(Light.Fade(tone, 1), null, new Rect(-5, -8, 10, 16), 2, 2);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
    }
}
