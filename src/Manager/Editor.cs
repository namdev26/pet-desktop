using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using D = System.Drawing;
using F = System.Windows.Forms;

// What there is to choose from: pictures of the cat, and dots of colour.
static class Editor
{
    // Dots to pick a colour from, per in a line. The last one is for every other colour there is.
    public static FrameworkElement Dots(string what, string[] palette, Color? now, Action<Color?> set, double size, int per = 8)
    {
        double gap = size * .3; var all = new WrapPanel { Width = per * (size + gap), ItemWidth = size + gap, ItemHeight = size + gap }; bool own = now != null && !palette.Any(h => Art.C(h) == now.Value);
        foreach (var hex in palette) { var c = Art.C(hex); var b = Ui.Thing(Dot(c, now == c, size, null), what + " " + hex, () => set(c)); b.ToolTip = null; all.Children.Add(b); }
        all.Children.Add(Ui.Thing(Dot(own ? now.Value : System.Windows.Media.Colors.White, own, size, "plus"), what + " khác", () => { var c = Ask(now); if (c != null) set(c); })); return all;
    }
    static Grid Dot(Color c, bool on, double size, string icon)
    {
        var g = new Grid { Width = size, Height = size }; if (on) { g.Children.Add(new Ellipse { Fill = Ui.Yellow, Margin = new Thickness(-6) }); g.Children.Add(new Ellipse { Fill = Brushes.White, Margin = new Thickness(-2.5) }); }
        if (icon != null && !on) g.Children.Add(new Icon(icon, size)); else g.Children.Add(new Ellipse { Fill = new SolidColorBrush(c), Stroke = Ui.Line, StrokeThickness = 3 }); return g;
    }
    public static Color? Ask(Color? now)
    {
        var start = now ?? System.Windows.Media.Colors.Gold;
        using (var pick = new F.ColorDialog { FullOpen = true, Color = D.Color.FromArgb(start.R, start.G, start.B) }) return pick.ShowDialog() != F.DialogResult.OK ? (Color?)null : Color.FromRgb(pick.Color.R, pick.Color.G, pick.Color.B);
    }
}
