using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// The corner with the pond: the cat with its rod, the bucket, the float.
public static class Pond
{
    public const double W = 330, H = 236, Floor = 206, CatX = 112; // the canvas, and where the cat sits on it
    static readonly Brush Ink = Palette.Brush("#7B4030"), Bank = Palette.Brush("#BFD58F"), BankDark = Palette.Brush("#A3BF74"), Water = Palette.Brush("#8FD0E8"), Light = Palette.Brush("#C3E9F5"), Deep = Palette.Brush("#6DB6D6"), Leaf = Palette.Brush("#7DBB62"), Red = Palette.Brush("#E9604F"), White = Palette.Brush("#FFFFFF"), Tin = Palette.Brush("#9FB4C7"), TinDark = Palette.Brush("#7F97AD"), Reed = Palette.Brush("#8A5B3F");
    static readonly Pen Edge = Palette.Pen(Ink, 2.2), Fine = Palette.Pen(Ink, 1.5), Thread = Palette.Pen(Palette.Brush("#A08C80"), 1.1), Ring = Palette.Pen(White, 1.6);
    static readonly Geometry
        Shore = Palette.Shape("M178,206 C166,196 186,184 214,183 C246,179 292,180 314,189 C328,196 322,210 300,214 C262,220 196,219 178,206Z"), Pool = Palette.Shape("M190,203 C184,195 200,189 222,188 C250,185 286,186 304,193 C314,199 306,207 288,209 C256,213 204,213 190,203Z"),
        Pad = Palette.Shape("M282,197 C287,193 298,193 301,197 L292,198 L300,201 C294,204 284,203 282,197Z"), Stem = Palette.Shape("M309,190 C308,176 311,164 309,152 M316,193 C317,182 315,174 318,166"), Cattail = Palette.Shape("M306.5,158 C306.5,146 311.5,146 311.5,158 C311.5,161 306.5,161 306.5,158Z M315.6,171 C315.6,162 320,162 320,171 C320,174 315.6,174 315.6,171Z"),
        Pail = Palette.Shape("M20,176 L54,176 L50,205 C50,208 24,208 24,205Z"), Rim = Palette.Shape("M18,176 C18,170 56,170 56,176 C56,182 18,182 18,176Z"), Handle = Palette.Shape("M19,176 C20,154 54,154 55,176"), Tail = Palette.Shape("M0,0 C-2,-8 -9,-13 -8,-18 C-3,-17 -1,-14 0,-11 C1,-14 4,-17 9,-18 C9,-12 3,-8 2,0Z");
    static readonly string[] Tails = { "#8FA86B", "#EE8296", "#4E7FB0", "#E39A4E", "#A694D6" };

    public static void Draw(DrawingContext dc, Rig rig, Coat coat, Angler a, Tackle k, double t, bool left = false)
    {
        if (left) dc.PushTransform(new ScaleTransform(-1, 1, W / 2, 0)); // the pond on the other side
        bool bite = a.Now == Angler.Doing.Bite, landed = a.Now == Angler.Doing.Landed;
        // water
        dc.DrawGeometry(Bank, Edge, Shore);
        dc.PushTransform(new RotateTransform(1.6 * Math.Sin(t * 1.1), 311, 192));
        dc.DrawGeometry(null, Palette.Pen(Reed, 2.2), Stem); dc.DrawGeometry(Reed, Fine, Cattail);
        dc.Pop();
        dc.DrawGeometry(Water, Fine, Pool);
        dc.PushClip(Pool);
        dc.DrawEllipse(Deep, null, new Point(252, 211), 46, 8);
        for (int i = 0; i < 3; i++) { double q = (t * .16 + i / 3.0) % 1; dc.PushOpacity(Math.Sin(q * Math.PI) * .8); dc.DrawLine(Palette.Pen(Light, 2.2), new Point(200 + i * 34 + 9 * q, 194 + i * 4), new Point(216 + i * 34 + 9 * q, 194 + i * 4)); dc.Pop(); }
        if (bite) { dc.PushOpacity(.3); dc.DrawEllipse(Ink, null, new Point(k.Float.X + 7, 204), 15, 4); dc.Pop(); } // a shadow down there
        foreach (var o in k.Ripples) { double q = o.Age / 1.5, e = 1 - (1 - q) * (1 - q); dc.PushOpacity((1 - q) * .9); dc.DrawEllipse(null, Ring, new Point(o.X, 198), 4 + 25 * o.Size * e, 1.4 + 6.5 * o.Size * e); dc.Pop(); }
        dc.Pop();
        if (bite && a.Catch != null && a.Catch.Rank >= Rank.Rare) Splendour.Below(dc, a.Catch, k.Float.X, t);
        dc.PushTransform(new TranslateTransform(1.6 * Math.Sin(t * .6), .6 * Math.Sin(t * 1.3))); dc.DrawGeometry(Leaf, Fine, Pad); dc.Pop();

        // bucket, fuller with every fish of today
        dc.DrawGeometry(null, Fine, Handle);
        dc.DrawGeometry(TinDark, Edge, Rim);
        for (int i = 0; i < Math.Min(5, (a.Today + 1) / 2); i++) { dc.PushTransform(new MatrixTransform(.9, 0, 0, .9, 26 + i * 5.5, 179 - i % 2 * 2)); dc.PushTransform(new RotateTransform(-22 + i * 11 + 7 * Math.Sin(t * 9 + i * 2) * Math.Max(0, Math.Sin(t * .7 + i * 1.9) - .8) * 5)); dc.DrawGeometry(Palette.Brush(Tails[i]), Fine, Tail); dc.Pop(); dc.Pop(); }
        dc.DrawGeometry(Tin, Edge, Pail);

        if (landed && a.Catch.Rank >= Rank.Rare) { var hook = k.Line; Splendour.Behind(dc, a.Catch, hook[hook.Length - 1] + new Vector(0, 26), a.Since, t); }

        // the cat puts its weight into it
        dc.PushTransform(new RotateTransform(k.Lean, CatX - 8, Floor));
        dc.PushTransform(new TranslateTransform(CatX - Art.W / 2, Floor - Art.Floor));
        rig.Draw(dc, coat, false);
        dc.Pop(); dc.Pop();

        // rod: thick at the grip, thin at the tip
        const int M = 14;
        var spine = Enumerable.Range(0, M + 1).Select(i => k.Rod(i / (double)M)).ToArray();
        dc.DrawGeometry(Ink, null, Ribbon(spine, 3.5, 1.5)); dc.DrawGeometry(Wood, null, Ribbon(spine, 2, .5));
        foreach (int i in new[] { 5, 9, 12 }) dc.DrawEllipse(null, Fine, spine[i], 1.7, 1.7); // rings for the line
        var hand = k.Hand;
        Vector up = spine[1] - spine[0]; up.Normalize(); var side = new Vector(-up.Y, up.X);
        dc.DrawLine(Palette.Pen(Ink, 8.6), hand - up * 11, hand + up * 7); dc.DrawLine(Palette.Pen(Cork, 5.4), hand - up * 11, hand + up * 7);
        var reel = hand + up * 15 + side * 6.5;
        dc.DrawLine(Fine, hand + up * 15, reel); dc.DrawEllipse(Palette.Brush("#C9CED6"), Fine, reel, 5.2, 5.2);
        var knob = reel + new Vector(6.5 * Math.Cos(k.Crank / 57.3), 6.5 * Math.Sin(k.Crank / 57.3));
        dc.DrawLine(Palette.Pen(Ink, 2.2), reel, knob); dc.DrawEllipse(Red, Fine, knob, 2.1, 2.1);

        // arm and paw around the grip
        Brush fur = Palette.Solid(Color.FromRgb(coat.Base.R, coat.Base.G, coat.Base.B));
        var shoulder = new Point(CatX + 9 + k.Lean * .75, Floor - 45);
        var elbow = new Point((shoulder.X + hand.X) / 2 - 1, Math.Max(shoulder.Y, hand.Y) + 5);
        var arm = new PathGeometry(new[] { new PathFigure(shoulder, new[] { new QuadraticBezierSegment(elbow, hand, true) }, false) });
        dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, W, H)), new EllipseGeometry(shoulder, 10, 10)));
        dc.DrawGeometry(null, Palette.Pen(Ink, 15), arm);
        dc.Pop();
        dc.DrawGeometry(null, Palette.Pen(Wardrobe.Cloth(coat.Clothes) ?? fur, 11), arm);
        dc.DrawEllipse(fur, Edge, hand, 6.6, 6);

        // line, and what hangs on it
        var line = k.Line; int last = line.Length - 1;
        dc.DrawGeometry(null, bite ? Taut : Thread, Curve(line));
        if (landed)
        {
            var c = a.Catch; var end = line[last];
            if (c.Rank >= Rank.Rare) end += Splendour.Shake(c, a.Since);
            dc.PushTransform(new TranslateTransform(end.X, end.Y));
            dc.PushTransform(new RotateTransform(k.FishTurn + (c.Shape == null ? 74 : 0)));
            dc.PushTransform(c.Shape == null ? new TranslateTransform(25 * c.Long, 0) : new TranslateTransform(0, 19));
            c.Draw(dc, left);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
        else if (!bite)
        {
            var f = k.Wet ? k.Float : line[last] + new Vector(0, 8);
            Vector hang = line[last] - line[last - 2];
            double tilt = k.Wet ? 7 * Math.Sin(t * 1.3) + (k.Float.X - 250) * .8 : Math.Atan2(-hang.X, hang.Y) * 57.3;
            if (k.Wet) dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, 199.5)));
            dc.PushTransform(new RotateTransform(tilt, f.X, f.Y));
            dc.DrawEllipse(White, Fine, f, 5, 6);
            dc.PushClip(new RectangleGeometry(new Rect(f.X - 9, f.Y - 12, 18, 12))); dc.DrawEllipse(Red, Fine, f, 5, 6); dc.Pop();
            dc.DrawLine(Fine, new Point(f.X, f.Y - 6), new Point(f.X, f.Y - 10));
            dc.Pop();
            if (k.Wet) dc.Pop();
        }
        foreach (var o in k.Drops) dc.DrawEllipse(Light, Fine, o.At, 2, 2.6);
        if (left) dc.Pop();
    }

    // The same pond, wide enough for a giant when k is 1. Seen from the feet of the cat, whose side of it stays where it is.
    public static void Wide(DrawingContext dc, double k, double t)
    {
        const double Near = 172;
        double wide = 1 + .95 * k, high = 1 + .15 * k, down = 7 * k - Floor * high;
        Func<double, double> at = x => Near - CatX + (x - Near) * wide;
        Func<Geometry, Geometry> grown = g => { g = g.Clone(); g.Transform = new MatrixTransform(wide, 0, 0, high, at(0), down); return g; }; // the lines stay as thick as they are
        dc.DrawGeometry(Bank, Edge, grown(Shore));
        dc.PushTransform(new TranslateTransform(at(311) - 311, 192 * high + down - 192)); dc.PushTransform(new RotateTransform(1.6 * Math.Sin(t * 1.1), 311, 192));
        dc.DrawGeometry(null, Palette.Pen(Reed, 2.2), Stem); dc.DrawGeometry(Reed, Fine, Cattail);
        dc.Pop(); dc.Pop();
        var pool = grown(Pool); dc.DrawGeometry(Water, Fine, pool);
        dc.PushClip(pool); dc.DrawEllipse(Deep, null, new Point(at(252), 211 * high + down), 46 * wide, 8 * high); dc.Pop();
        dc.PushTransform(new TranslateTransform(at(291) - 291, 199 * high + down - 199)); dc.DrawGeometry(Leaf, Fine, Pad); dc.Pop();
    }

    static readonly Brush Wood = Palette.Brush("#D9A05B"), Cork = Palette.Brush("#F0C894");
    static readonly Pen Taut = Palette.Pen(Palette.Brush("#8C776B"), 1.3);

    // a smooth line through the points
    static Geometry Curve(Point[] q)
    {
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(q[0], false, false);
            for (int i = 1; i < q.Length - 1; i++) x.QuadraticBezierTo(q[i], q[i] + (q[i + 1] - q[i]) * .5, true, true);
            x.LineTo(q[q.Length - 1], true, true);
        }
        g.Freeze();
        return g;
    }
    static Geometry Ribbon(Point[] q, double thick, double thin)
    {
        var left = new List<Point>(); var right = new List<Point>();
        for (int i = 0; i < q.Length; i++)
        {
            Vector d = q[Math.Min(q.Length - 1, i + 1)] - q[Math.Max(0, i - 1)]; d.Normalize();
            var n = new Vector(-d.Y, d.X) * (thick + (thin - thick) * i / (q.Length - 1.0));
            left.Add(q[i] + n); right.Insert(0, q[i] - n);
        }
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var x = g.Open()) { x.BeginFigure(left[0], true, true); x.PolyLineTo(left.Skip(1).Concat(right).ToArray(), true, true); }
        g.Freeze();
        return g;
    }
}
