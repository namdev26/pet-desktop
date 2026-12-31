using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

// When it rains. A few times a day, for about a minute, and never while the user is busy with something the cats keep out of.
static class Weather
{
    static readonly Random rnd = new Random();
    static StormWindow window;
    static double next = double.NaN;

    public static IEnumerable<Overlay> Windows { get { return window == null ? Enumerable.Empty<Overlay>() : new Overlay[] { window }; } }
    static bool Fitting { get { return !Program.Away && !Scenes.Meeting && !Scenes.GoingHome && !Scenes.Blocking && !Haul.Shown; } }

    public static double Top(Point p) { return F.Screen.FromPoint(new D.Point((int)(p.X * Program.Scale), (int)(p.Y * Program.Scale) - 2)).Bounds.Top / Program.Scale; }

    // At the user's wish: as soon as there is a cat with time and room for it.
    static bool wanted;
    public static void Call() { wanted = true; }

    static bool Begin()
    {
        if (window != null) return true;
        var fit = Program.Everyone.Where(c => !Haul.Has(c)).Select(c => c.Mind).Where(m => Storm.Fits(m) && Storm.HasRoom(m, Top)).ToList();
        if (!Fitting || fit.Count == 0) return false;
        window = new StormWindow(new Storm(fit[rnd.Next(fit.Count)], Program.World, rnd));
        return true;
    }

    public static void Tick(double dt)
    {
        if (double.IsNaN(next)) next = Program.Now + 60 * (20 + 30 * rnd.NextDouble());
        if (wanted && Begin()) wanted = false;
        if (window == null && Program.Now > next) next = Program.Now + 60 * (Scenes.Idle < 60 && Begin() ? 90 + 90 * rnd.NextDouble() : 2);
        if (window == null) return;
        if (!Fitting) Stop(); else if (!window.Tick(dt)) Stop();
    }

    public static void Stop() { if (window == null) return; window.Storm.Free(); window.Close(); window = null; }
}

class StormWindow : Overlay
{
    const double W = 2 * Storm.Reach + 20, High = 470, Low = 14; // room above and below the ground, in the units of the cats
    public readonly Storm Storm;
    double size;
    public StormWindow(Storm storm) : base(true)
    {
        Storm = storm; storm.Top = Weather.Top;
        storm.Head = mind => { var c = Program.Everyone.FirstOrDefault(o => o.Mind == mind); return c != null ? c.Head : new Point(0, -132); };
    }

    public bool Tick(double dt)
    {
        if (!Storm.Step(dt, Program.World, Program.Everyone.Where(c => !Haul.Has(c)).Select(c => c.Mind).ToList())) return false;
        bool first = size != Brain.Size;
        if (first) { size = Brain.Size; SetSize(W * size, (High + Low) * size); }
        MoveTo(Storm.Anchor - W / 2 * size, Storm.Ground - High * size);
        if (first || Program.Due(false, 1)) Redraw();
        if (!Visible) { Show(); Raise(); }
        return true;
    }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new MatrixTransform(size, 0, 0, size, W / 2 * size, High * size));
        StormArt.Draw(dc, Storm);
        dc.Pop();
    }
}
