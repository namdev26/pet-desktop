using System.Collections.Generic;
using System.Windows.Media;

// Brushes, pens and shapes for everything that is drawn. All of them are frozen: the pictures are made on one thread and painted on others.
// What is asked for by text is read once and kept, because it is drawn many times a second.
public static class Palette
{
    static readonly Dictionary<string, Brush> brushes = new Dictionary<string, Brush>();
    static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();

    public static Brush Brush(string color)
    {
        Brush b;
        if (!brushes.TryGetValue(color, out b)) brushes[color] = b = Solid(Art.C(color));
        return b;
    }
    public static Geometry Shape(string path)
    {
        Geometry g;
        if (!shapes.TryGetValue(path, out g)) { g = Geometry.Parse(path); g.Freeze(); shapes[path] = g; }
        return g;
    }

    public static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    // full in the middle, nothing at the edge
    public static Brush Round(Color c) { var b = new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B)); b.GradientStops.Add(new GradientStop(c, .45)); b.Freeze(); return b; }
    public static Pen Pen(Brush b, double width)
    {
        var p = new Pen(b, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        return p;
    }
}
