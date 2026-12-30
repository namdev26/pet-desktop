using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

public struct Ledge
{
    public double X1, X2, Y;
    public Ledge(double x1, double x2, double y) { X1 = x1; X2 = x2; Y = y; }
    public bool Spans(double x) { return x >= X1 && x <= X2; }
}

// What the cats can stand on. Old is the previous scan: one missed scan must not drop a cat.
public class World
{
    public Ledge[] Floors = new Ledge[0], Ledges = new Ledge[0], Old = new Ledge[0];

    // The floor of the screen this point is on, or of the nearest one.
    public Ledge FloorBelow(double x, double y)
    {
        return Floors.OrderBy(f => f.Spans(x) ? 0 : Math.Min(Math.Abs(x - f.X1), Math.Abs(x - f.X2)))
                     .ThenBy(f => f.Y >= y - 2 ? f.Y - y : 1e6).First();
    }

    // Moving from one x to another at height y. The outer edges of the screens are walls, and so is a neighbour screen
    // whose floor is higher than y. Between two screens side by side the way is open.
    public double Keep(double x, double from, double y, double margin)
    {
        var own = FloorBelow(from, y);
        if (!Floors.Any(f => f.Spans(x + margin) && f.Y >= y - 2)) x = Math.Min(x, own.X2 - margin);
        if (!Floors.Any(f => f.Spans(x - margin) && f.Y >= y - 2)) x = Math.Max(x, own.X1 + margin);
        return x;
    }

    // Places to stand for a while where there is no edge: the top of a chat box, the middle of the screen.
    static readonly Dictionary<string, Ledge> perches = new Dictionary<string, Ledge>();
    static readonly Dictionary<string, double> until = new Dictionary<string, double>();
    public static IEnumerable<Ledge> Perches { get { return perches.Values; } }
    public static void SetPerch(string name, Ledge l, double end) { perches[name] = l; until[name] = end; }
    public static void DropPerch(string name) { perches.Remove(name); until.Remove(name); }
    public static void Expire(double now) { if (until.Count > 0) foreach (var name in until.Where(u => now > u.Value).Select(u => u.Key).ToList()) DropPerch(name); }

    // Where a cat stands to be noticed by someone looking at eye in this window: on the nearest edge, a little to the side.
    public Point Beside(Point eye, Rect window)
    {
        const double aside = 130;
        double best = 350;
        Point? spot = null;
        foreach (var l in Ledges)
        {
            double low = Math.Max(l.X1, window.Left) + Brain.Margin, high = Math.Min(l.X2, window.Right) - Brain.Margin;
            if (l.Y < window.Top || l.Y > window.Bottom + 2 || high - low < 40) continue;
            double x = Math.Max(low, eye.X + aside <= high ? eye.X + aside : Math.Min(high, eye.X - aside));
            double far = Math.Abs(l.Y - (eye.Y - 15)) + Math.Max(0, Math.Abs(x - eye.X) - aside) / 2;
            if (far < best) { best = far; spot = new Point(x, l.Y); }
        }
        if (spot != null) return spot.Value;
        // no edge around: whatever is below the eye
        var floor = FloorBelow(eye.X, eye.Y);
        double beside = eye.X + aside < floor.X2 - Brain.Margin ? eye.X + aside : eye.X - aside;
        return new Point(beside, Landing(beside, eye.Y));
    }

    // The height something falling from (x, y) lands on.
    public double Landing(double x, double y)
    {
        double land = FloorBelow(x, y).Y;
        foreach (var l in Ledges.Concat(Old).Concat(Perches))
            if (l.Spans(x) && l.Y >= y && l.Y < land) land = l.Y;
        return land;
    }
}
