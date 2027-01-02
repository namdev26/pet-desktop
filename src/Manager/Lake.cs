using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A piece of the shore from the way in, as the place where the cats of a page sit.
class Lake : FrameworkElement
{
    const int W = 1500, H = 633;
    static BitmapSource all;
    static BitmapSource All
    {
        get
        {
            if (all != null) return all;
            var v = new DrawingVisual(); using (var dc = v.RenderOpen()) Welcome.Place.Draw(dc, W, H, 459, 0);
            var b = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return all = b;
        }
    }

    readonly double wide, anchor; readonly CornerRadius round; readonly double edge;
    BitmapSource piece; Size cut;
    // wide: how wide the whole shore would be. anchor: which part of it, 0 left to 1 right
    public Lake(double wide, double anchor, double edge = 2, CornerRadius? round = null)
    {
        this.wide = wide; this.anchor = anchor; this.edge = edge; this.round = round ?? new CornerRadius(17);
        IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); // cut to the pixels once, the cats in front of it move all the time
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; if (w < 1 || h < 1) return;
        if (piece == null || cut != RenderSize)
        {
            var from = PresentationSource.FromVisual(this); double px = from == null ? 1 : from.CompositionTarget.TransformToDevice.M11;
            double z = Math.Max(wide / W, Math.Max(w / W, h / H));
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (var on = v.RenderOpen()) { on.PushClip(Shape(w, h)); on.DrawImage(All, new Rect(anchor * (w - W * z), h - H * z, W * z, H * z)); on.Pop(); if (edge > 0) on.DrawGeometry(null, Palette.Pen(Manager.Ink, edge), Shape(w, h)); }
            var b = new RenderTargetBitmap((int)Math.Ceiling(w * px), (int)Math.Ceiling(h * px), 96 * px, 96 * px, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); piece = b; cut = RenderSize;
        }
        dc.DrawImage(piece, new Rect(0, 0, piece.Width, piece.Height));
    }
    Geometry Shape(double w, double h)
    {
        double e = edge / 2, r = round.TopLeft, l = round.BottomLeft; var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new Point(e, e + r), true, true);
            x.ArcTo(new Point(e + r, e), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); x.LineTo(new Point(w - e - r, e), true, true);
            x.ArcTo(new Point(w - e, e + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); x.LineTo(new Point(w - e, h - e - l), true, true);
            x.ArcTo(new Point(w - e - l, h - e), new Size(l, l), 0, false, SweepDirection.Clockwise, true, true); x.LineTo(new Point(e + l, h - e), true, true);
            x.ArcTo(new Point(e, h - e - l), new Size(l, l), 0, false, SweepDirection.Clockwise, true, true);
        }
        g.Freeze(); return g;
    }
}

// Only the head of a cat in a circle: who it is, wherever there is no room for all of it.
class Head : FrameworkElement
{
    static readonly Dictionary<string, BitmapSource> kept = new Dictionary<string, BitmapSource>();
    readonly Coat coat; readonly double size; readonly string back; readonly bool edge;
    // edge: white around it, as on the stickers
    public Head(Coat coat, double size, string back = "#D6ECFF", bool edge = false)
    {
        this.coat = coat ?? Nobody; this.size = size; this.back = back; this.edge = edge;
        Width = Height = size; VerticalAlignment = VerticalAlignment.Center; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }
    static readonly Coat Nobody = new Coat("?", Fur.Plain, "#E9E2D8");
    protected override void OnRender(DrawingContext dc)
    {
        int pixels = (int)Math.Ceiling(size * Program.Scale); string key = coat.Look + pixels + back; BitmapSource face;
        if (!kept.TryGetValue(key, out face))
        {
            if (kept.Count > 120) kept.Clear();
            kept[key] = face = new Shot { Coat = coat, Close = true, Glow = false, Back = Art.C(back) }.Print(pixels);
        }
        var b = new ImageBrush(face); double r = size / 2;
        double line = size < 34 ? 2 : Ui.Thick, inner = r - (edge ? 3 : 0);
        if (edge) dc.DrawEllipse(Brushes.White, null, new Point(r, r), r, r);
        dc.DrawEllipse(b, Palette.Pen(Ui.Line, line), new Point(r, r), inner - line / 2, inner - line / 2);
    }
}

// The cats of one page. The one under the mouse moves all the time, the others only stir now and then.
class Cast
{
    class Actor { public Portrait Cat; public FrameworkElement Under; public Mood Mood; public double Waited; }
    readonly List<Actor> all = new List<Actor>();
    int turn;

    public Portrait Add(Coat coat, double zoom, Mood mood = Mood.Sit, Prop prop = Prop.None, bool king = false, FrameworkElement under = null)
    {
        var p = new Portrait(zoom) { Coat = coat, On = true, Rig = new Rig(2 + all.Count * 1.3), Prop = prop, King = king };
        var a = new Actor { Cat = p, Under = under ?? p, Mood = mood };
        for (int i = 0; i < 45; i++) Move(a, .033, mood);
        all.Add(a);
        return p;
    }
    public void Set(Portrait p, Mood mood) { foreach (var a in all.Where(a => a.Cat == p)) a.Mood = mood; }
    public void Clear() { all.Clear(); }

    static void Move(Actor a, double dt, Mood mood)
    {
        bool walk = mood == Mood.Walk; // holds a stride
        var look = a.Cat.IsVisible ? System.Windows.Input.Mouse.GetPosition(a.Cat) - new Point(a.Cat.Width / 2, a.Cat.Height / 2) : new Vector();
        a.Cat.Rig.Update(dt, mood, walk ? 1.3 : 0, walk ? 78 : 0, 0, false, look);
    }
    public void Tick(double dt)
    {
        turn++;
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i]; if (!a.Cat.IsVisible) continue;
            a.Waited += dt; bool over = a.Under.IsMouseOver;
            if (!over && (turn + i) % 6 != 0) continue;
            double passed = Math.Min(.2, a.Waited); a.Waited = 0;
            Move(a, passed, over && a.Mood != Mood.Sleep ? Mood.Happy : a.Mood);
            a.Cat.InvalidateVisual();
        }
    }
}

// Cats side by side on the shore, each with its name. They keep their places when the window gets wider.
class Shore : Grid
{
    class Seat { public FrameworkElement What; public double Wide, Slim; }
    readonly List<Seat> seats = new List<Seat>();
    readonly Canvas canvas = new Canvas();
    public Shore(double height, double wide, double anchor) { Height = height; Children.Add(new Lake(wide, anchor)); Children.Add(canvas); SizeChanged += delegate { Place(); }; }
    public void Clear() { seats.Clear(); canvas.Children.Clear(); }
    // x: where on the shore, 0 to 1. slim: the same in a narrow window, below 0 when there is no room for it. low: above the lower edge
    public void Add(FrameworkElement what, double x, double slim, double low)
    {
        seats.Add(new Seat { What = what, Wide = x, Slim = slim }); canvas.Children.Add(what); Canvas.SetBottom(what, low);
        what.SizeChanged += delegate { Place(); };
    }
    public void Place()
    {
        foreach (var s in seats)
        {
            double x = ActualWidth < 560 ? s.Slim : s.Wide; s.What.Visibility = x < 0 ? Visibility.Collapsed : Visibility.Visible;
            Canvas.SetLeft(s.What, Math.Round(x * ActualWidth - s.What.ActualWidth / 2));
        }
    }
    // the name under the feet, as on the screen
    public static UIElement Plate(string name, bool own, string dot = null)
    {
        var inside = new StackPanel { Orientation = Orientation.Horizontal };
        if (dot != null) inside.Children.Add(new System.Windows.Shapes.Ellipse { Width = 7, Height = 7, Fill = Palette.Brush(dot), Margin = new Thickness(0, 1, 5, 0) });
        var words = Manager.Text(name, 11.5, true); words.MaxWidth = 90; words.TextTrimming = TextTrimming.CharacterEllipsis; inside.Children.Add(words);
        return new Border { Child = inside, Background = Palette.Brush(own ? "#FFF3D6" : "#D6ECFF"), BorderBrush = Manager.Ink, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 0, 8, 2), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, -6, 0, 0) };
    }
}
