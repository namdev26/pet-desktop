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
    // this very cat, once with each choice
    public static UIElement Pictures<T>(Coat coat, IEnumerable<T> all, string[] names, Func<T, bool> chosen, Action<Coat, T> set, Action changed)
    {
        var row = new WrapPanel { Margin = new Thickness(-3, 0, -3, 2) };
        int i = 0;
        foreach (var one in all)
        {
            var value = one;
            var sample = coat.Copy(); set(sample, value);
            var b = Manager.Press(new Portrait(.34) { Coat = sample, On = true, Rig = new Rig(2) }, chosen(value) ? Manager.Lit : Brushes.White, names[i], () => { set(coat, value); changed(); });
            b.ToolTip = names[i++];
            b.Margin = new Thickness(3);
            if (chosen(value)) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            row.Children.Add(b);
        }
        return row;
    }

    // dots to pick a colour from. With none also "no colour", and at the end every colour there is.
    public static UIElement Dots(string what, string[] palette, Color? now, Action<Color?> set, bool none = false)
    {
        var row = new WrapPanel { Margin = new Thickness(-3, 4, -3, 0) };
        Action<Color?, string> dot = (c, label) =>
        {
            bool chosen = Equals(c, now);
            var face = new Grid { Width = 26, Height = 26 };
            face.Children.Add(new Ellipse { Fill = c == null ? Palette.Brush("#43201A") : new SolidColorBrush(c.Value), Stroke = chosen ? Manager.Ink : Palette.Brush("#D9C8B0"), StrokeThickness = chosen ? 3 : 1.2, Margin = c == null ? new Thickness(5) : new Thickness(0) });
            if (c == null && chosen) face.Children.Add(new Ellipse { Stroke = Manager.Ink, StrokeThickness = 2 });
            row.Children.Add(Dot(face, what + " " + label, () => set(c)));
        };
        if (none) dot(null, "tự nhiên");
        foreach (var hex in palette) dot(Art.C(hex), hex);
        if (now != null && !palette.Any(h => Art.C(h) == now.Value)) dot(now, "tự chọn");
        var plus = new Grid { Width = 26, Height = 26 };
        plus.Children.Add(new Ellipse { Fill = Brushes.White, Stroke = Manager.Ink, StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 3, 2 } });
        plus.Children.Add(Manager.Text("+", 16, true));
        row.Children.Add(Dot(plus, what + ", màu khác", () =>
        {
            var start = now ?? System.Windows.Media.Colors.Gold;
            using (var pick = new F.ColorDialog { FullOpen = true, Color = D.Color.FromArgb(start.R, start.G, start.B) })
            {
                if (pick.ShowDialog() != F.DialogResult.OK) return;
                set(Color.FromRgb(pick.Color.R, pick.Color.G, pick.Color.B));
            }
        }));
        return row;
    }

    static Button Dot(UIElement face, string name, Action act)
    {
        var b = Manager.Press(face, Brushes.Transparent, name, act);
        b.BorderBrush = Brushes.Transparent; b.Padding = new Thickness(1); b.Margin = new Thickness(1);
        return b;
    }
}
