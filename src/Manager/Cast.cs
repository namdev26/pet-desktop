using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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

// The cats of one page.
class Cast
{
    class Actor { public Portrait Cat; public FrameworkElement Under; public Mood Mood; public double Waited; }
    readonly List<Actor> all = new List<Actor>();
    public static int Every = 1; // a new picture of each at every so many-th tick, of which there are 30 to 45 a second. The one under the mouse gets one every time
    public static int Pace(double pixels, double strain) { return Math.Max(1, (int)Math.Round(strain * Math.Max(1, pixels / 3e6))); } // all of it is drawn without the graphics card: fewer in a huge window and on a slow computer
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
            if (!over && (turn + i) % Every != 0) continue;
            double passed = Math.Min(.2, a.Waited); a.Waited = 0;
            Move(a, passed, over && a.Mood != Mood.Sleep ? Mood.Happy : a.Mood);
            a.Cat.InvalidateVisual();
        }
    }
}
