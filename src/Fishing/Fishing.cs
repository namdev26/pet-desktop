using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using F = System.Windows.Forms;

// Fishing in the app: who fishes, where the pond is, and when.
static class Fishing
{
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i); // when something was touched last. Not what: there is no keyboard hook in this app.

    public static readonly Angler Game = new Angler(new Random());
    public static bool On, Left; // Left: the pond is to the left of the cat
    public static Action Changed = delegate { }; // for the page
    static FishWindow window;
    static double x = double.NaN, y;
    static int touched;
    static double until, proudUntil; // takes a break until then; has just caught something rare

    public static void Load(string text)
    {
        foreach (var l in text.Split('\n'))
        {
            var p = l.Trim().Split(' '); double a, b;
            if (p[0] == "on") On = p.Length > 1 && p[1] == "1";
            long r; if (p[0] == "giant" && p.Length == 2 && long.TryParse(p[1], out r)) Haul.Paid = r;
            int k; if (p[0] == "crown" && p.Length == 3 && long.TryParse(p[1], out r) && int.TryParse(p[2], out k)) Throne.Restore(r, k);
            if (p[0] == "left") Left = p.Length > 1 && p[1] == "1";
            if (p[0] == "at" && p.Length == 3 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { x = a; y = b; }
        }
        if (Account.Ready) { var was = new Angler(new Random()); was.Load(text); before = was.Save() == "dried 0" ? "" : was.Save(); } else Game.Load(text);
        Game.Bites = () => { if (window != null) window.Bite(Game.Catch.Rank >= Rank.Rare); };
        Game.Lands = () =>
        {
            var c = Game.Catch;
            latest = Array.IndexOf(Species.All, c);
            if (window != null) window.Say(c.Name + (c.Rank == Rank.Junk ? "" : " " + Species.Kilos(Game.Weight)) + (Game.Record && c.Rank != Rank.Junk ? " (kỷ lục!)" : "") + "! " + c.Say);
            if (c.Rank >= Rank.Rare) { proudUntil = Program.Now + 45; }
            if (c.Rank == Rank.Legend) Party.Begin(Middle, c);
            Crowd.See(null, Guests.Label(Guests.MyCoat), c);
            Save();
            Changed();
        };
    }
    public static void Keep() { Save(); Changed(); }
    static void Save() { Saves.Write(Saves.Fish, string.Format(CultureInfo.InvariantCulture, "on {0}\nat {1:0} {2:0}\nleft {3}\ngiant {4}\n", On ? 1 : 0, double.IsNaN(x) ? 0 : x, y, Left ? 1 : 0, Haul.Paid) + Throne.Save + (Account.Ready ? before : Game.Save())); }

    // The bag from before there were accounts. It stays in the file until somebody signs in, and after that in a copy of its own.
    static string before = "";
    // True when that was now.
    public static bool PutAway()
    {
        if (before == "") return false;
        if (Saves.Read(Saves.OldFish) == "") Saves.Write(Saves.OldFish, Saves.Read(Saves.Fish));
        if (Saves.Read(Saves.OldFish) == "") return false; // no room on the disk
        before = ""; Save(); return true;
    }
    public static IEnumerable<Outfit> OldClothes { get { var was = new Angler(new Random()); string text = Saves.Read(Saves.OldFish); was.Load(text != "" ? text : Saves.Read(Saves.Fish)); return was.Owned; } }

    // The bag as the server has it. quiet: the line has just come up, what was caught meanwhile is no news for the friends.
    public static void Take(Dictionary<string, object> bag, bool quiet)
    {
        int today = Game.Today; int which = Array.IndexOf(Species.All, Game.Take(bag));
        if (which >= 0 && !quiet) latest = which; else if (Game.Today != today) latest = 99;
        Changed();
    }

    public static void Switch(bool on) { On = on; until = 0; Save(); Changed(); }
    public static void TurnAround() { Left = !Left; Save(); Changed(); if (window != null) window.Fit(); }
    public static void MoveTo(double left, double top) { x = left; y = top; if (window != null) window.Put(x, y); Save(); }

    // It is at the pond right now.
    public static bool Busy { get { return On && Account.Open && !Scenes.GoingHome && Program.Now > until; } }
    // The cat is needed elsewhere. True when it was fishing.
    public static bool GetUp(double seconds)
    {
        if (!Busy) return false;
        until = Program.Now + seconds;
        Assign();
        return true;
    }
    // In the line about my cat that friends get, in place of the number of cats: 1 as usual, 2 fishing, 3 has just caught something rare.
    // In front of that the last catch, two digits, and how many today. Versions from before there was fishing take it for a number and do not mind.
    public static int Sign { get { return !Busy ? 1 : (Program.Now < proudUntil ? 3 : 2) + 10 * latest + 1000 * Math.Min(9999, Game.Today); } }
    static int latest = 99; // place in Species.All, 99 for nothing yet
    public static void Read(string cat, out int sign, out Species caught, out int today)
    {
        int n; if (!int.TryParse(cat.Split('\t')[0], out n)) n = 1;
        sign = n % 10; if (sign < 1 || sign > 3) sign = 1;
        int which = n / 10 % 100; caught = which < Species.All.Length && n >= 1000 ? Species.All[which] : null;
        today = n / 1000;
    }

    // The cat friends see goes fishing, so it does not run about at the same time.
    static void Assign()
    {
        var fisher = Busy ? Program.cats.FirstOrDefault(c => c.Coat == Guests.MyCoat && (c.Mind.Fishing || !c.Mind.Out && c.Mind.Note == null && c.Mind.Mood != Mood.Held)) : null;
        foreach (var c in Program.cats)
        {
            if (c == fisher) { c.Mind.Fishing = c.Mind.Out = true; continue; }
            if (!c.Mind.Fishing) continue;
            c.Mind.Fishing = false;
            var at = window != null ? window.CatAt : new Point(200, 0);
            c.Mind.Return(at.X, at.Y - 30);
        }
    }

    public static void Tick(double dt)
    {
        var i = new LastInput { Size = 8 };
        GetLastInputInfo(ref i);
        bool now = i.Time != touched; touched = i.Time;
        Haul.Tick(dt, now);
        Game.Luck = Throne.Mine ? 1.5 : 1;
        if (On && Busy && !Haul.Busy) Game.Step(dt, now); // all paws are on the rope
        Assign();
        bool show = Busy && !Program.Away && !Haul.Busy;
        if (show && window == null)
        {
            Place();
            window = new FishWindow(x, y);
        }
        if (window == null) return;
        if (!On) { window.Quiet(); window.Close(); window = null; return; }
        if (window.Visible != show) { window.Quiet(); window.Visible = show; if (show) window.Raise(); }
        if (show) window.Tick(dt);
    }

    // The lower right corner to begin with, and never off the screens.
    static void Place()
    {
        double w = Pond.W * Brain.Size, h = Pond.H * Brain.Size, s = Program.Scale;
        bool seen = !double.IsNaN(x) && F.Screen.AllScreens.Any(z => z.WorkingArea.Contains((int)((x + w / 2) * s), (int)((y + h / 2) * s)));
        if (seen && !(x == 0 && y == 0)) return;
        var a = F.Screen.PrimaryScreen.WorkingArea;
        x = a.Right / s - w - 12; y = a.Bottom / s - h * Pond.Floor / Pond.H - 14 * Brain.Size;
    }
    // The cat at my pond laughs about somebody else, or answers those who laugh about it.
    public static void Laugh(string words) { if (window != null) window.Laugh(words); }
    public static void Answer(string words) { if (window != null) window.Say(words); }
    public static void Resize() { if (window != null) window.Fit(); }
    public static IEnumerable<Overlay> Windows { get { return (window != null && window.Visible ? new Overlay[] { window } : new Overlay[0]).Concat(Haul.Windows).Concat(Throne.Windows).Concat(Party.Windows); } }
    // After the cats have moved: what lies over them. seen: they are on the screen.
    public static void Adorn(double dt, bool seen) { Throne.Tick(dt, seen); Party.Tick(dt, seen); }
    // My cat at the pond, when it is there.
    public static bool Spot(out Overlay pond, out Point feet, out Point head) { bool there = window != null && window.Visible; pond = window; feet = there ? window.CatAt : new Point(); head = there ? window.Head : new Point(); return there; }
    // of the pond, on the ground
    public static Point Middle { get { Place(); return new Point(x + Pond.W * Brain.Size / 2, y + Pond.Floor * Brain.Size); } }

    // where my cat sits at it
    static double SeatX { get { return (Left ? Pond.W - Pond.CatX : Pond.CatX) * Brain.Size; } }
    public static Point Seat { get { Place(); return new Point(x + SeatX, y + Pond.Floor * Brain.Size); } }
    public static void SitAt(Point seat) { MoveTo(seat.X - SeatX, seat.Y - Pond.Floor * Brain.Size); }

    public static void Menu()
    {
        var m = new F.ContextMenuStrip();
        m.Items.Add("Sổ cá").Click += delegate { Program.OpenPage(Tab.Fish); };
        m.Items.Add(Left ? "Quay sang phải" : "Quay sang trái").Click += delegate { TurnAround(); };
        m.Items.Add("Thôi câu").Click += delegate { Switch(false); };
        Program.Popup(m);
    }
}
