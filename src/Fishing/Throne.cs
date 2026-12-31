using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// Who got the last giant is king of the pond until somebody else gets one: a crown, and what that giant brings along. There is only one.
// The host of the round says who it is, and everybody passes that on with the next ones, for those who were not there.
static class Throne
{
    static int king; static Species fish; static long slot; static double hearAt, shyAt; // king: see Giant.Hash. slot: the round it was won in
    static ThroneWindow window, back; // before and behind the cat
    static readonly Random rnd = new Random();

    // An earlier one than the one that is known changes nothing. When two hosts had one at the same time, all take the same of them.
    public static void Crown(long won, int who) { if (who == 0 || won < slot || won == slot && king != 0 && who >= king) return; bool other = who != king; Restore(won, who); Fishing.Keep(); if (other) Tell(); }
    static void Tell()
    {
        var f = Guests.Cloud.Friends().FirstOrDefault(x => Giant.Hash(x.Id) == king); if (!Mine && f == null) return; // nobody I know
        Feed.Add(new Post { Kind = "king", Id = "king" + slot + "-" + king, From = Mine ? Feed.Me : f.Id, Name = Mine ? "" : f.Name, Text = fish.Name, At = Giant.Start(slot) * 1000 });
    }
    public static bool Is(string friend) { return king != 0 && king == Giant.Hash(friend); }
    public static void Restore(long won, int who) { slot = won; king = who; fish = Giant.Fish(Giant.Start(won)); }
    public static string Save { get { return king == 0 ? "" : "crown " + slot + " " + king + "\n"; } }
    public static bool Mine { get { return king != 0 && king == Giant.Hash(Guests.Cloud.Id); } }
    public static void Announce(Pull p) { long ago = Giant.SlotOf(p.Round) - slot; if (king != 0 && ago > 0 && ago <= Giant.Longest) { p.King = king; p.Ago = (int)ago; } }

    static void Hear()
    {
        if (Program.Now < hearAt || !Guests.Online || !Guests.Cloud.Connected) return;
        hearAt = Program.Now + 2;
        foreach (var p in Guests.Cloud.Pulls().Where(p => p.King != 0))
            if (p.Ago > 0 || p.Host && p.Round != Haul.Round && Guests.Cloud.Now / 1000.0 > p.Round + Giant.Length + Giant.Tally + Giant.Known) Crown(Giant.SlotOf(p.Round) - p.Ago, p.King);
    }

    // seen: the cats are on the screen
    public static void Tick(double dt, bool seen)
    {
        Hear();
        Point feet = new Point(), head = new Point(); double step = 0; CatWindow cat = null; Overlay body = null;
        bool there = seen && king != 0 && (Mine && Fishing.Spot(out body, out feet, out head) || Find(out cat, ref feet, ref head, ref step));
        if (!there) { if (window != null) { window.Close(); back.Close(); window = back = null; } return; }
        if (window == null) { window = new ThroneWindow(null); back = new ThroneWindow(cat ?? body); }
        window.Tick(dt, fish.Shape, feet, head, step, null);
        back.Tick(dt, fish.Shape, feet, head, step, cat ?? body);
        if (fish.Shape == "shark") Shy(cat, feet);
    }
    static bool Find(out CatWindow cat, ref Point feet, ref Point head, ref double step)
    {
        cat = Program.Everyone.FirstOrDefault(c => c.Visible && (Mine ? c.Friend == null && c.Coat == Guests.MyCoat : c.Friend != null && Giant.Hash(c.Friend) == king));
        if (cat == null) return false;
        feet = cat.Feet; head = cat.Head; step = cat.Mind.Step;
        return true;
    }

    // Nobody likes to sit next to a shark.
    static void Shy(CatWindow cat, Point feet)
    {
        if (Program.Now < shyAt || Scenes.GoingHome || Scenes.Meeting) return;
        shyAt = Program.Now + .5;
        var near = Program.Everyone.Select(c => c.Mind).FirstOrDefault(m => (cat == null || m != cat.Mind) && m.Free && m.Wear == Prop.None && (m.Mood == Mood.Sit || m.Mood == Mood.Walk) && Math.Abs(m.X - feet.X) < 120 * Brain.Size && Math.Abs(m.Y - feet.Y) < 50 * Brain.Size);
        if (near == null) return;
        double left = Program.World.Floors.Min(f => f.X1) + Brain.Margin, right = Program.World.Floors.Max(f => f.X2) - Brain.Margin, away = near.X < feet.X ? -1 : 1, far = Math.Max(80, 280 * Brain.Size), to = near.X + away * far;
        if (to < left || to > right) to = feet.X - away * far;
        near.Send(new Point(to, near.Y), Mood.Sit, 2, Mimic.Pick(rnd, "Né né, cá mập kìa!", "Trùm tới, chạy!", "Đừng cắn tui!", "Dạ em né liền!"));
        shyAt = Program.Now + 7;
    }

    public static IEnumerable<Overlay> Windows { get { return window != null ? new Overlay[] { window, back } : new Overlay[0]; } }
}

// Lies over the king, or behind it, and follows it. A window of its own, because the pictures of the cats are kept and used again.
class ThroneWindow : Overlay
{
    const double W = 300, H = 392, X = 150, Y = 312; // the canvas, and where the feet are on it
    double t, step, size; string shape; Point head;
    Overlay behind; double sorted = -9;
    public ThroneWindow(Overlay behind) : base(true) { this.behind = behind; }

    public void Tick(double dt, string giant, Point feet, Point top, double steps, Overlay cat)
    {
        t += dt; shape = giant; head = top; step = steps;
        bool first = size != Brain.Size;
        if (first) { size = Brain.Size; SetSize(W * size, H * size); }
        MoveTo(feet.X - X * size, feet.Y - Y * size);
        if (first || Program.Due(true, behind == null ? 1 : 2)) Redraw(); // it is there for minutes, so not more often than it takes
        if (!Visible) { Show(); Raise(); }
        if (cat != null && (cat != behind || t - sorted > 1)) { behind = cat; sorted = t; Under(cat); } // others come to the top now and then
    }
    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(size, size)); dc.PushTransform(new TranslateTransform(X, Y));
        if (behind != null) ThroneArt.Behind(dc, shape, t, step); else ThroneArt.Draw(dc, shape, head, t);
        dc.Pop(); dc.Pop();
    }
}

// (0, 0) is between the feet, head the top of the head.
static class ThroneArt
{
    static readonly Brush Ink = Palette.Brush("#7B4030");
    static readonly Pen Edge = Palette.Pen(Ink, 2.6), Fine = Palette.Pen(Ink, 1.5);
    static readonly Geometry Top = Palette.Shape("M-21,3 C-22,-5 -24,-13 -27,-20 C-21,-17 -16,-13 -13,-8 C-10,-16 -5,-23 0,-30 C5,-23 10,-16 13,-8 C16,-13 21,-17 27,-20 C24,-13 22,-5 21,3 C10,7.5 -10,7.5 -21,3Z"), Band = Palette.Shape("M-21.5,3.5 C-10,8 10,8 21.5,3.5 L22.5,-3 C10,1.5 -10,1.5 -22.5,-3Z"),
        Near = Palette.Shape("M-96,0 C-88,27 88,27 96,0"), Far = Palette.Shape("M-96,0 C-88,-23 88,-23 96,0");
    static readonly string[] Things = { "Ly trà sữa rỗng", "Deadline tuần trước", "Phím Esc", "Đơn xin nghỉ phép" }; // what so many arms are good for

    static uint Tone(string shape) { return shape == "whale" ? 0x6FC4F2u : shape == "shark" ? 0x5C9BE0u : 0xF08CC0u; }

    public static void Behind(DrawingContext dc, string shape, double t, double step)
    {
        uint tone = Tone(shape); var middle = new Point(0, -66);
        Light.Glow(dc, middle, 142, 138, tone, .5 + .08 * Math.Sin(t * 2));
        Light.Beams(dc, middle, 146, 14, t * 11, 0xFFE08A, .5); Light.Beams(dc, middle, 124, 10, -t * 8, tone, .42);
        Light.Glow(dc, new Point(0, 2), 104, 20, 0xFFE08A, .8); // a light on the ground it stands on
        if (shape == "whale")
        {
            uint[] bow = { 0xFF8FA0, 0xFFC27A, 0xFFEE8F, 0x9BE3A8, 0x8CCBF5, 0xC3A6F2 };
            for (int i = 0; i < bow.Length; i++) dc.DrawGeometry(null, Light.Line(bow[i], .62, 5.6), Arch(118 - i * 5.2, -26));
            foreach (int side in new[] { -1, 1 }) Cloud(dc, new Point(side * 104, -22 + 2 * Math.Sin(t * 1.4 + side)), .9);
        }
        if (shape == "shark") { Ring(dc, Far, t, .8); Swim(dc, t, false); }
        if (shape == "octopus") Arms(dc, t, step);
        if (shape == "whale") Companion(dc, t, false);
    }

    public static void Draw(DrawingContext dc, string shape, Point head, double t)
    {
        if (shape == "whale") { Spout(dc, head, t); Companion(dc, t, true); }
        if (shape == "shark") { Swim(dc, t, true); Ring(dc, Near, t, 1); }
        Crown(dc, head, t);
        // gold dust that rises all around
        for (int i = 0; i < 7; i++) { double q = (t * (.22 + .1 * Light.Any(i)) + Light.Any(i + 20)) % 1, side = i % 2 == 0 ? -1 : 1; Light.Spark(dc, new Point(side * (48 + 62 * Light.Any(i + 40)) + 5 * Math.Sin(t * 1.6 + i), 4 - 168 * q), (.35 + .4 * Light.Any(i + 60)) * Light.Swell(q), i % 3 == 0 ? Tone(shape) : 0xFFCB45, t * 40 + i * 30); }
    }

    public static void Crown(DrawingContext dc, Point head, double t)
    {
        dc.PushTransform(new TranslateTransform(head.X, head.Y + 7 + 1.4 * Math.Sin(t * 2.6))); dc.PushTransform(new RotateTransform(head.X * .3 + 2.2 * Math.Sin(t * 1.7)));
        Light.Glow(dc, new Point(0, -10), 46, 36, 0xFFE27A, .85);
        dc.DrawGeometry(Light.Down(0xFFF2A8, 0xF7AE2E), Edge, Top);
        dc.PushClip(Top);
        dc.DrawGeometry(Light.Fade(0xFFFFFF, .35), null, Palette.Shape("M-27,-22 L-4,-22 L-10,8 L-27,8Z"));
        double shine = t * .45 % 1 * 130 - 50; dc.DrawLine(Light.Line(0xFFFFFF, .75, 6), new Point(shine - 8, 10), new Point(shine + 8, -34)); // runs over it every other second
        dc.Pop();
        dc.DrawGeometry(Light.Down(0xE8574A, 0xB52A33), Fine, Band);
        foreach (int i in new[] { -2, -1, 0, 1, 2 }) dc.DrawEllipse(Light.Down(0xFFF6CF, 0xFFC94D), null, new Point(i * 8.4, 2.6 - Math.Abs(i) * .9), 1.9, 1.9);
        Gem(dc, new Point(0, -13), 4.8, 0xFF9AA6, 0xD92B4B); Gem(dc, new Point(-13.5, -5.5), 3, 0xA8E6FF, 0x2F8FD6); Gem(dc, new Point(13.5, -5.5), 3, 0xB9F2C0, 0x2FA46A);
        foreach (var p in new[] { new Point(-27, -21), new Point(0, -31), new Point(27, -21) }) { dc.DrawEllipse(Light.Down(0xFFFFFF, 0xFFD35C), Fine, p, 3.6, 3.6); dc.DrawEllipse(Light.Fade(0xFFFFFF, 1), null, p + new Vector(-1, -1.2), 1.1, 1.1); }
        double blink = t * .7 % 1; Light.Spark(dc, new[] { new Point(0, -31), new Point(27, -21), new Point(-27, -21) }[(int)(t * .7) % 3], 1.1 * Light.Swell(blink), 0xFFD35C, 60 * blink);
        dc.Pop(); dc.Pop();
    }
    static void Gem(DrawingContext dc, Point p, double r, uint light, uint dark) { dc.DrawEllipse(Light.Down(light, dark), Fine, p, r, r * 1.15); dc.DrawEllipse(Light.Fade(0xFFFFFF, .95), null, p + new Vector(-r * .3, -r * .45), r * .3, r * .26); }

    static readonly Dictionary<int, Geometry> arches = new Dictionary<int, Geometry>();
    static Geometry Arch(double r, double y) { Geometry g; int key = (int)(r * 10); if (!arches.TryGetValue(key, out g)) { var s = new StreamGeometry(); using (var x = s.Open()) { x.BeginFigure(new Point(-r, y), false, false); x.ArcTo(new Point(r, y), new Size(r, r * 1.02), 0, false, SweepDirection.Clockwise, true, false); } s.Freeze(); arches[key] = g = s; } return g; }
    static void Cloud(DrawingContext dc, Point p, double k)
    {
        foreach (var c in new[] { new Vector(-15, 2), new Vector(14, 3), new Vector(-2, -5), new Vector(1, 5) }) dc.DrawEllipse(Light.Fade(0x9CCBE6, .55), null, p + c * k + new Vector(0, 1.6), 14 * k, 11 * k);
        foreach (var c in new[] { new Vector(-15, 2), new Vector(14, 3), new Vector(-2, -5), new Vector(1, 5) }) dc.DrawEllipse(Light.Fade(0xFFFFFF, 1), null, p + c * k, 13 * k, 10 * k);
    }

    // The whale lends its fountain: five jets, the middle one the highest, and what falls back sprays.
    static void Spout(DrawingContext dc, Point head, double t)
    {
        double y = head.Y - 22, beat = 1 + .07 * Math.Sin(t * 5);
        Light.Glow(dc, new Point(head.X, y - 40), 62, 52, 0xBFEBFF, .8);
        for (int pass = 0; pass < 3; pass++) for (int i = -2; i <= 2; i++)
        {
            double high = (64 - 15 * Math.Abs(i)) * beat, wide = i * 21 + (i == 0 ? 3 * Math.Sin(t * 3) : 0), drop = Math.Abs(i) * 15;
            var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(new Point(head.X, y), false, false); x.BezierTo(new Point(head.X + wide * .1, y - high * .8), new Point(head.X + wide * .55, y - high * 1.18), new Point(head.X + wide, y - high + drop), true, true); }
            g.Freeze(); dc.DrawGeometry(null, pass == 0 ? Light.Line(0x3F8FC4, 1, 9.4 - Math.Abs(i)) : pass == 1 ? Light.Line(0x7CCBF0, 1, 6.6 - Math.Abs(i)) : Light.Line(0xEAF9FF, .95, 2.4), g);
        }
        for (int i = 0; i < 3; i++) { double a = t * 6 + i * 2.1; dc.DrawEllipse(Light.Fade(0xFFFFFF, .95), Light.Line(0x7CCBF0, .8, 1), new Point(head.X - 9 + i * 9, y + 1 + Math.Sin(a)), 6, 4.6); } // foam where it comes out
        for (int i = 0; i < 14; i++)
        {
            int arm = i % 5 - 2; double q = (t * (.9 + .4 * Light.Any(i)) + Light.Any(i + 9)) % 1, high = (64 - 15 * Math.Abs(arm)) * beat, x = head.X + arm * 21 * (1 + .5 * q) + (Light.Any(i + 30) - .5) * 16, r = 3.6 * (1 - .45 * q);
            dc.DrawEllipse(Light.Fade(0x6FC0EA, 1 - q * .8), null, new Point(x, y - high + Math.Abs(arm) * 15 + 74 * q * q - 8 * Math.Sin(q * Math.PI)), r * .86, r * 1.2);
        }
        for (int i = 0; i < 8; i++) { double q = (t * .2 + i * .125) % 1; Light.Bubble(dc, new Point((i % 2 == 0 ? -1 : 1) * (58 + 46 * Light.Any(i)) + 7 * Math.Sin(t * 1.7 + i), 2 - 160 * q), 4 + 6 * Light.Any(i + 12), Light.Swell(q)); }
    }
    // Its own little one swims around it.
    static void Companion(DrawingContext dc, double t, bool front)
    {
        double w = t * .9, near = Math.Sin(w); if (near > 0 != front) return;
        double k = .25 + .045 * near, x = 98 * Math.Cos(w);
        dc.PushTransform(new MatrixTransform(near > 0 ? -k : k, 0, 0, k, x, -44 + 9 * near + 4 * Math.Sin(t * 2.2))); GiantArt.Draw(dc, "whale", t, .1); dc.Pop();
    }

    // Water that runs in a circle around the cat.
    static void Ring(DrawingContext dc, Geometry half, double t, double k)
    {
        dc.PushTransform(new TranslateTransform(0, 3));
        dc.DrawGeometry(null, Light.Line(0x4FA3E0, .3 * k, 21), half); dc.DrawGeometry(null, Light.Line(0x3F8FC4, .95 * k, 12.5), half); dc.DrawGeometry(null, Light.Line(0x7CCBF0, k, 9), half);
        foreach (int i in new[] { 0, 1 }) { var foam = new Pen(Light.Fade(0xFFFFFF, .95 * k), i == 0 ? 2.8 : 1.7) { DashCap = PenLineCap.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, DashStyle = new DashStyle(i == 0 ? new double[] { 5, 6, 2, 7 } : new double[] { 3, 9 }, (half == Near ? 1 : -1) * t * (i == 0 ? 9 : 14)) }; dc.PushTransform(new TranslateTransform(0, i == 0 ? -2.4 : 2.4)); dc.DrawGeometry(null, foam, half); dc.Pop(); }
        dc.Pop();
    }
    // Two small ones patrol in it, half out of the water.
    static void Swim(DrawingContext dc, double t, bool front)
    {
        for (int i = 0; i < 2; i++)
        {
            double w = t * 1.25 + i * Math.PI, near = Math.Sin(w), x = 94 * Math.Cos(w), k = .27 + .05 * near, y = 3 + 20 * near; if (near > 0 != front) continue;
            dc.PushClip(new RectangleGeometry(new Rect(x - 60, y - 60, 120, 60 + 4)));
            dc.PushTransform(new MatrixTransform(near > 0 ? -k : k, 0, 0, k, x, y - 4 + 2 * Math.Sin(t * 4 + i))); GiantArt.Draw(dc, "shark", t, .25); dc.Pop(); dc.Pop();
            for (int j = 0; j < 6; j++) { double q = (t * 1.9 + j / 6.0) % 1, back = near > 0 ? 1 : -1; dc.DrawEllipse(Light.Fade(0xFFFFFF, 1 - q), Light.Line(0x7CCBF0, 1 - q, 1), new Point(x - back * (22 - 46 * q), y + 2 - 15 * Math.Sin(q * Math.PI) * (.5 + .5 * Light.Any(j))), 3.4 * (1 - q * .5), 3 * (1 - q * .5)); } // the wake
        }
    }

    // Eight arms from behind its back, thick at the root and curled at the tip. They swing with the steps, and a little on their own.
    static void Arms(DrawingContext dc, double t, double step)
    {
        for (int i = 0; i < 8; i++)
        {
            int side = i % 2 == 0 ? -1 : 1, row = i / 2; double wave = Math.Sin(t * 2 + row * 1.3 + side + step * .5), lift = -.1 + row * .32 + .1 * wave, x = side * 12, y = -26 - row * 11, a = lift;
            const int N = 22; double part = (124 - row * 5) / N; var at = new Point[N + 1];
            for (int k = 0; k <= N; k++) { at[k] = new Point(x, y); double q = k / (double)N; a += .012 + .15 * q * q * q * (1.1 + .3 * wave) + .03 * Math.Sin(q * 6 + t * 2.4 + row); x += side * Math.Cos(a) * part; y -= Math.Sin(a) * part; }
            // one shape for all of it: a line for every piece costs ten times as much
            var skin = new StreamGeometry { FillRule = FillRule.Nonzero }; var gloss = new StreamGeometry(); var cups = new StreamGeometry(); var up = new Point[N + 1]; var low = new Point[N + 1]; var shine = new Point[N + 1];
            using (var dots = cups.Open()) for (int k = 0; k <= N; k++)
            {
                double r = 8 - 5.6 * k / N; Vector d = at[Math.Min(N, k + 1)] - at[Math.Max(0, k - 1)]; d.Normalize(); var n = new Vector(d.Y, -d.X) * side; up[k] = at[k] + n * r; low[N - k] = at[k] - n * r; shine[k] = at[k] + n * r * .5;
                if (k % 2 == 1 && k < N - 1) { var c = at[k] - n * r * .4; dots.BeginFigure(c, false, false); dots.LineTo(c + d * .1, true, false); }
            }
            using (var o = skin.Open()) { o.BeginFigure(up[0], true, true); o.PolyLineTo(up, true, true); o.ArcTo(low[0], new Size(2.4, 2.4), 0, false, side > 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true); o.PolyLineTo(low, true, true); }
            using (var o = gloss.Open()) { o.BeginFigure(shine[2], false, false); o.PolyLineTo(shine.Skip(3).Take(N - 6).ToArray(), true, true); }
            skin.Freeze(); gloss.Freeze(); cups.Freeze();
            dc.DrawGeometry(Palette.Brush(row % 2 == 0 ? "#F093A6" : "#E57F96"), Edge, skin); dc.DrawGeometry(null, Light.Line(0xFFFFFF, .42, 2), gloss); dc.DrawGeometry(null, Light.Line(0xFFE1E8, 1, 3.6), cups);
            if (row < 1 || row > 2) continue;
            var hand = at[N - 5]; dc.PushTransform(new MatrixTransform(.62, 0, 0, .62, hand.X + side * 9, hand.Y - 9)); dc.PushTransform(new RotateTransform(side * 8 + 9 * wave)); Species.Find(Things[(row - 1) * 2 + (side + 1) / 2]).Draw(dc); dc.Pop(); dc.Pop();
        }
    }
}
