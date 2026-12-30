using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// The rules of fishing. All it knows of the user is whether the keyboard or the mouse was touched just now, never which key.
// It counts the time somebody works, not the strokes: hammering the keys catches nothing more.
public class Angler
{
    public enum Doing { Waiting, Bite, Landed }
    public class Entry { public int Count; public double Best; }

    public Doing Now { get; private set; }
    public Species Catch { get; private set; } // on the hook, or just landed
    public double Weight { get; private set; }
    public bool Record { get; private set; }
    public int Dried; // dried fish, the money
    public int Today; // caught since the app was started
    public readonly Dictionary<string, Entry> Book = new Dictionary<string, Entry>();
    public readonly HashSet<Outfit> Owned = new HashSet<Outfit>();
    readonly Dictionary<string, int> moved = new Dictionary<string, int>(); // given to me, less what I gave away or paid with. The book only counts what was caught.
    public Action Bites = delegate { }, Lands = delegate { };
    public double Since; // in this state

    readonly Random rnd;
    double line, need; // how long the line has been in, and how long this fish takes
    double pull, heavy;
    double idle, shift; // nobody there for so long; at work without a break for so long

    public int Stock(string fish) { Entry e; int m; return Math.Max(0, (Book.TryGetValue(fish, out e) ? e.Count : 0) + (moved.TryGetValue(fish, out m) ? m : 0)); }
    public void Move(string fish, int by) { int m; moved.TryGetValue(fish, out m); moved[fish] = m + by; }
    public bool Enough(Wardrobe w) { return Enough(w.Price); }
    public bool Enough(KeyValuePair<string, int>[] price) { return price.All(p => Stock(p.Key) >= p.Value); }
    public bool Buy(Wardrobe w)
    {
        if (Owned.Contains(w.Kind) || !Pay(w)) return false;
        Owned.Add(w.Kind);
        return true;
    }
    public bool Pay(Wardrobe w) { return Pay(w.Price); }
    public bool Pay(KeyValuePair<string, int>[] price)
    {
        if (!Enough(price)) return false;
        foreach (var p in price) Move(p.Key, -p.Value);
        return true;
    }
    // Clothes on their way to a friend: "skin|Pirate". had: they were there already, then it is the fish they cost.
    public static string PackClothes(Wardrobe w) { return "skin|" + w.Kind; }
    public bool UnpackClothes(string text, out Wardrobe w, out bool had)
    {
        var p = (text ?? "").Split('|'); Outfit o; w = null; had = false;
        if (p.Length != 2 || p[0] != "skin" || !Enum.TryParse(p[1], out o) || (w = Wardrobe.Of(o)) == null) return false;
        had = !Owned.Add(o);
        if (had) foreach (var f in w.Price) Move(f.Key, f.Value);
        return true;
    }
    // A present on its way: "Cá rô|5".
    public static string Pack(string fish, int n) { return fish + "|" + n; }
    public bool Unpack(string text, out string fish, out int n)
    {
        var p = (text ?? "").Split('|'); fish = p[0]; n = 0;
        if (p.Length != 2 || !Species.All.Contains(Species.Find(fish)) || !int.TryParse(p[1], out n) || n < 1 || n > Largest) return false;
        Move(fish, n);
        return true;
    }
    public const int Largest = 99; // present

    // Pulled out together with friends.
    public void Haul(Species giant, double weight, IEnumerable<KeyValuePair<Species, int>> share)
    {
        Note(giant, weight);
        foreach (var s in share) Move(s.Key.Name, s.Value);
    }
    void Note(Species s, double weight)
    {
        Entry e;
        if (!Book.TryGetValue(s.Name, out e)) Book[s.Name] = e = new Entry();
        Record = weight > e.Best;
        e.Count++; e.Best = Math.Max(e.Best, weight);
    }

    public Angler(Random rnd) { this.rnd = rnd; Cast(); }

    public bool Tired { get { return shift > 3600; } } // an hour without a break
    public double Calm { get { return Math.Max(0, Math.Min(1, (idle - 20) / 60)); } } // the water, while nobody works
    public double Luck = 1; // more for the king of the pond
    public double Pulled { get { return Math.Min(1, pull / heavy); } }
    double calmest; // the best moment of this cast
    public double Nibble { get { return Now == Doing.Waiting ? Math.Max(0, (line / need - .9) / .1) : 0; } } // something is sniffing at the bait

    // about a minute from fish to fish
    void Cast() { Now = Doing.Waiting; Since = 0; line = 0; need = 32 + 40 * rnd.NextDouble(); calmest = 0; Catch = null; }

    public void Step(double dt, bool touched)
    {
        Since += dt;
        idle = touched ? 0 : idle + dt;
        bool working = idle < 4;
        if (idle > 180) shift = 0; else if (working) shift += dt;
        calmest = Math.Max(calmest, Calm);
        if (Now == Doing.Waiting)
        {
            line += dt * (working ? 1 : .45) * (Tired ? .3 : 1);
            if (line < need) return;
            Pick();
            Now = Doing.Bite; Since = 0; pull = 0;
            Bites();
        }
        else if (Now == Doing.Bite)
        {
            // Whatever is done at the desk reels it in. It stays on the hook until somebody is back.
            if (working) pull += dt * 1.7;
            if (pull < heavy || Since < 2.5) return;
            Note(Catch, Weight);
            Dried += Catch.Worth; Today++;
            Now = Doing.Landed; Since = 0;
            Lands();
        }
        else if (Since > (Catch.Rank >= Rank.Rare ? 9 : 5.5)) Cast();
    }

    // The angler of a friend, seen from here: nothing is decided, only what they caught is shown.
    public void Follow(Species caught, int today)
    {
        Today = today;
        if (caught == null) return;
        Catch = caught; Now = Doing.Bite; Since = 0; pull = 0; heavy = 1;
    }
    public void StepAlong(double dt)
    {
        Since += dt;
        if (Now == Doing.Bite) { pull = Since / 4; if (Since > 4) { Now = Doing.Landed; Since = 0; } }
        else if (Now == Doing.Landed && Since > (Catch.Rank >= Rank.Rare ? 9 : 5.5)) Cast();
    }

    void Pick()
    {
        // a quiet pond brings the rare ones closer
        double r = rnd.NextDouble(), luck = (1 + 3 * calmest) * Luck;
        var rank = r < .0004 * luck ? Rank.Legend : r < .0075 * luck ? Rank.Rare : r < .0075 * luck + .2 ? Rank.Good : r > .87 ? Rank.Junk : Rank.Common;
        var some = Species.All.Where(s => s.Rank == rank).ToArray();
        Catch = some[rnd.Next(some.Length)];
        Weight = Catch.Least + (Catch.Most - Catch.Least) * Math.Pow(rnd.NextDouble(), 2.2); // big ones are seldom
        heavy = 6 + 5 * (int)Catch.Rank + 6 * rnd.NextDouble();
    }

    // "dried 12", then one line per kind: count, best, name
    public string Save() { return "dried " + Dried + string.Concat(Book.Select(b => "\n" + b.Value.Count + " " + b.Value.Best.ToString("0.###", CultureInfo.InvariantCulture) + " " + b.Key)) + string.Concat(moved.Where(m => m.Value != 0).Select(m => "\nmoved " + m.Value + " " + m.Key)) + string.Concat(Owned.Select(o => "\nown " + o)); }
    public void Load(string text)
    {
        foreach (var l in text.Split('\n'))
        {
            var p = l.Trim().Split(new[] { ' ' }, 3); int n; double best;
            if (p.Length == 2 && p[0] == "dried" && int.TryParse(p[1], out n)) Dried = Math.Max(0, n);
            else if (p.Length == 3 && p[0] == "moved" && int.TryParse(p[1], out n) && Species.Find(p[2]) != null) moved[p[2]] = n;
            else if (p.Length == 2 && p[0] == "own") { Outfit o; if (Enum.TryParse(p[1], out o) && Wardrobe.Of(o) != null) Owned.Add(o); }
            else if (p.Length == 3 && int.TryParse(p[0], out n) && n > 0 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out best) && Species.Find(p[2]) != null) Book[p[2]] = new Entry { Count = n, Best = best };
        }
    }
}
