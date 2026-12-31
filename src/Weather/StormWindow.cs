using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

// When it rains. A few times a day, for about a minute, and never while the user is busy with something the cats keep out of.
// Friends who are online have it at the same second and over the same cat first; from there on it runs after whoever is nearest on each screen.
static class Weather
{
    static readonly Random rnd = new Random();
    static StormWindow window;
    static double next = double.NaN; // for who is alone

    public static IEnumerable<Overlay> Windows { get { return window == null ? Enumerable.Empty<Overlay>() : new Overlay[] { window }; } }
    static bool Fitting { get { return !Program.Away && !Scenes.Meeting && !Scenes.GoingHome && !Scenes.Blocking && !Haul.Shown; } }

    public static double Top(Point p) { return F.Screen.FromPoint(new D.Point((int)(p.X * Program.Scale), (int)(p.Y * Program.Scale) - 2)).Bounds.Top / Program.Scale; }

    // ---- who can be rained on ----

    static Brain angler; // stands for my cat at the pond, that is a window of its own
    public static List<Brain> Cats()
    {
        var all = Program.Everyone.Where(c => !Haul.Has(c)).Select(c => c.Mind).ToList(); Overlay pond; Point feet, head;
        bool there = Fishing.Spot(out pond, out feet, out head);
        if (angler == null && there) { angler = new Brain(feet.X, feet.Y, rnd) { Wear = Prop.Rod, Hold = Mood.Sit }; angler.Set(Mood.Sit, 1); }
        if (angler != null) angler.Out = !there;
        if (there) { angler.X = feet.X; angler.Y = feet.Y; angler.Clothes = Guests.MyCoat.Clothes; angler.Dog = Guests.MyCoat.IsDog; all.Add(angler); }
        return all;
    }
    public static Point Head(Brain mind)
    {
        Overlay pond; Point feet, head; if (mind == angler && Fishing.Spot(out pond, out feet, out head)) return head;
        var c = Program.Everyone.FirstOrDefault(o => o.Mind == mind); return c != null ? c.Head : new Point(0, -132);
    }
    // Whose cat it is, for all screens the same. Null for those of mine that nobody else sees.
    static string Owner(Brain mind)
    {
        if (mind == angler) return Guests.Cloud.Id;
        var c = Program.Everyone.FirstOrDefault(o => o.Mind == mind); return c == null ? null : c.Friend ?? (c.Coat == Guests.MyCoat ? Guests.Cloud.Id : null);
    }

    // ---- together ----

    const int Slot = 7200, Spread = 5400; // seconds: one in every two hours
    static long round; static double until; // the one that is due, and how long it may wait for a cat with time and room
    static string target; // whose cat it goes for first
    static long past, called; // the last one of those that come by themselves; when somebody last called one for all
    const int Pause = 180;

    public static long Start(long slot) { return slot * Slot + Giant.Dice(slot, 77, Spread); }
    static bool Together { get { return Guests.Online && Guests.Cloud.Connected && Guests.Cloud.Id != null; } }
    static long Clock { get { return Guests.Cloud.Now / 1000; } }

    // The same one of them on every computer, whatever order they are in.
    public static string Lot(long round, IEnumerable<string> ids) { return ids.OrderBy(i => Giant.Dice(round, Giant.Hash(i), 1 << 20)).ThenBy(i => i, StringComparer.Ordinal).FirstOrDefault(); }

    // At the user's wish: as soon as there is a cat with time and room for it, and for all friends who are here.
    public static void Call()
    {
        round = Together ? Clock : 1; until = double.MaxValue; target = Lot(round, Cats().Where(Ready).Select(Owner).Where(o => o != null));
        if (!Together || Clock - called < Pause) return; // the others have just had one
        called = Clock;
        foreach (var f in Guests.Cloud.Friends().Where(Guests.Alive)) { var c = Guests.CoatOf(f.Id); if (c != null && c.Talks) Guests.Cloud.Send(f.Id, "pet", Sign + round + " " + target); }
    }
    public const string Sign = "m "; // in front of the round, in a letter
    // A friend called one. False when it comes to nothing: too old, or right after another.
    public static bool Hear(string words)
    {
        var p = words.Substring(Sign.Length).Split(' '); long when; if (!long.TryParse(p[0], out when) || Math.Abs(Clock - when) > 60 || Clock - called < Pause) return false;
        called = Clock; round = when; until = Program.Now + 60; target = p.Length > 1 && p[1] != "" ? p[1] : null; return true;
    }

    static bool Ready(Brain m) { return Storm.Fits(m) && Storm.HasRoom(m, Top); }
    static bool Begin()
    {
        if (window != null) return true;
        var fit = Cats().Where(Ready).ToList();
        if (!Fitting || fit.Count == 0) return false;
        bool together = Together && round > 1; long lot = round; int k = 0;
        Func<IList<Brain>, Brain> choose = some => { var shared = some.Where(m => Owner(m) != null).ToList(); string who = Lot(lot + ++k, shared.Select(Owner)); return who == null ? some[rnd.Next(some.Count)] : shared.First(m => Owner(m) == who); };
        Brain first = null;
        if (together)
        {
            first = target == null ? null : fit.FirstOrDefault(m => Owner(m) == target);
            if (first == null && target != null && Clock - lot < 12) return false; // busy for a moment, or not here at all
        }
        window = new StormWindow(new Storm(first ?? (together ? choose(fit) : fit[rnd.Next(fit.Count)]), Program.World, rnd) { Choose = together ? choose : null });
        return true;
    }

    public static void Tick(double dt)
    {
        if (double.IsNaN(next)) next = Program.Now + 60 * (20 + 30 * rnd.NextDouble());
        if (window == null && Together)
        {
            long slot = Clock / Slot, start = Start(slot);
            if (slot != past && Clock >= start) { past = slot; if (Clock - start < 20) { round = start; until = Program.Now + 90; target = Lot(start, Guests.Cloud.Friends().Where(Guests.Alive).Select(f => f.Id).Concat(new[] { Guests.Cloud.Id })); } }
            next = Math.Max(next, Program.Now + 60 * 20);
        }
        else if (window == null && Program.Now > next) next = Program.Now + 60 * (Scenes.Idle < 60 && Begin() ? 90 + 90 * rnd.NextDouble() : 2);
        if (round != 0 && (Program.Now > until || Begin())) round = 0;
        if (window == null) return;
        if (!Fitting || !window.Tick(dt)) { Stop(); return; }
        if (angler != null && angler.WordsLeft > 0) { Fishing.Answer(angler.Words); angler.WordsLeft = 0; } // the pond has the bubble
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
        storm.Head = Weather.Head;
    }

    public bool Tick(double dt)
    {
        if (!Storm.Step(dt, Program.World, Weather.Cats())) return false;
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
