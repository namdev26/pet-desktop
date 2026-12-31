using System;
using System.Collections.Generic;
using System.Linq;

// What one of us does in a round. Everybody sends this to their friends.
public class Pull
{
    public string Id;
    public long Round; // the second at which it starts, by the clock of the server
    public int Effort; // seconds at work so far
    public int Heaves; // a bit for every "HÒ DÔ" they were in time for
    public bool Active; // at it right now
    public bool Awake; // was in it when it began, the fish is as heavy as there are of those
    public bool Offers; // is fishing, so it can bite there
    public bool Host; // it did: this one pulls it out of the own pond, and decides who gets it
    public bool Joined; // pressed the button to help there
    public int King, Ago; // who got the last one that it knows of, see Giant.Hash, and how many before this one that was. 0 ago: this one, only the host says that
    public bool In { get { return Host || Joined; } }
}

// The rules of the giant fish. When it comes follows from the clock, so nobody has to be asked. It bites at one who is fishing, and that
// computer decides how it ends: when every computer added it up for itself, two of them could end up with two different winners.
public static class Giant
{
    public const double Gather = 20, Length = 60, Tally = 2.5; // seconds: they line up, they pull, the last news come in
    public const int Calls = 4; // of "HÒ DÔ" in a round
    public const double CallLength = 3.5;
    // after it is out: they draw lots, it is known who gets it, that one runs off with it, and all is over. When it got away it is over sooner.
    public const double Lots = 1.2, Known = 4.2, Chase = 6.4, Over = Chase + 16, Away = 8;
    const int Slot = 450, Spread = 150; // one in every seven and a half minutes, so five to ten from one to the next

    // The same number on every computer.
    public static int Dice(long round, int which, int sides)
    {
        ulong x = (ulong)round * 0x9E3779B97F4A7C15UL + (ulong)which * 0xD1B54A32D192ED03UL;
        x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 27; x *= 0x94D049BB133111EBUL; x ^= x >> 31;
        return (int)(x % (ulong)sides);
    }

    // When the one of this slot starts. Slots are counted from 1970, so nobody has to tell anybody.
    // Every version knows these seconds. Those from the evening of 30/12/2026 have one more halfway between two of them.
    public static long Start(long slot) { return slot * Slot + (long)Gather + Dice(slot, 0, Spread + 1); }
    // The one that is on right now, or 0. Not when it is almost over.
    public static long Planned(double now)
    {
        long round = Start((long)(now / Slot));
        return now >= round - Gather && now < round + Length * .75 ? round : 0;
    }

    public static double Call(long round, int k) { return 9 + 14 * k + Dice(round, 10 + k, 4); } // seconds after the start
    // Which "HÒ DÔ" is on, or -1.
    public static int Calling(long round, double since)
    {
        for (int k = 0; k < Calls; k++) { double s = since - Call(round, k); if (s >= 0 && s < CallLength) return k; }
        return -1;
    }

    public static Species Fish(long round) { return Species.Giants[Dice(round, 1, Species.Giants.Length)]; }
    public static double Weight(long round) { var f = Fish(round); return Math.Round(f.Least + (f.Most - f.Least) * Math.Pow(Dice(round, 2, 1000) / 1000.0, 1.6)); }

    public static int Heads(IEnumerable<Pull> all) { return all.Count(p => p.Awake); }
    // The host first, then who helps. Older versions pull without being asked, those count only while they are fishing.
    public static List<Pull> Everybody(IEnumerable<Pull> told, IEnumerable<Friend> anglers)
    {
        return told.Where(p => p.In || !p.Offers && anglers.Any(f => f.Id == p.Id)).OrderBy(p => !p.Host).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
    }
    public const double Offer = -15, Choose = -12, Settled = -4; // seconds: who fishes has said so, one of them is it, and that is not changed any more
    // One of these, the same on every computer that knows of the same ones.
    public static Pull First(long round, IEnumerable<Pull> some) { return some.OrderBy(p => Dice(round, 2000 + Hash(p.Id), 1 << 20)).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault(); }

    // A name in 20 bits, never 0.
    public static int Hash(string id) { uint h = 2166136261; foreach (char c in id ?? "") h = (h ^ c) * 16777619; return id == null ? 0 : (int)(h % 1048575) + 1; }
    public static long SlotOf(long round) { return round / Slot; }
    public const int Longest = 63; // so many rounds ago can be told
    // All of that goes behind the comma of the seconds: the rules of the server allow no field more, and older versions cut it off.
    public static double Mark(Pull p) { return ((p.Host ? 3 : p.Joined ? 2 : 1) + ((long)p.King << 3) + ((long)p.Ago << 23) + 1) / 2147483648.0; }
    public static void Read(Pull p, double part)
    {
        if (part <= 0) return;
        double x = part * 2147483648.0; long code = (long)Math.Round(x) - 1; int kind = (int)(code & 7);
        if (Math.Abs(x - code - 1) > .01 || kind == 7) { p.Joined = true; return; } // .25 or .125, from the evening of 30/12/2026
        p.Offers = kind == 1; p.Joined = kind == 2; p.Host = kind == 3; p.King = (int)(code >> 3 & 0xFFFFF); p.Ago = (int)(code >> 23 & 63);
    }

    // Everybody at work two thirds of the time is enough, and so is less with good "HÒ DÔ"s.
    public static double Need(int heads) { return 45.0 * Math.Max(1, heads); }
    static int Count(int bits) { int n = 0; for (int k = 0; k < Calls; k++) n += bits >> k & 1; return n; }
    public static int Score(Pull p) { return p.Effort + 3 * Count(p.Heaves); }

    // One who heaves alone moves little, all together a lot.
    public static double Total(ICollection<Pull> all)
    {
        double sum = all.Sum(p => (double)p.Effort); int heads = Math.Max(1, Heads(all));
        for (int k = 0; k < Calls; k++) { int n = all.Count(p => (p.Heaves >> k & 1) == 1); sum += 3 * n * (1 + Math.Min(1.0, n / (double)heads)); }
        return sum;
    }
    public static double Done(ICollection<Pull> all) { return Math.Min(1, Total(all) / Need(Heads(all))); }
    public static Pull Best(IEnumerable<Pull> all) { return all.Where(p => Score(p) > 0).OrderByDescending(Score).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault(); }

    // Those who pulled draw lots, one of them gets everything.
    public static List<Pull> Hopeful(IEnumerable<Pull> all) { return all.Where(p => Score(p) > 0).OrderBy(p => p.Id, StringComparer.Ordinal).ToList(); }
    // Only the host asks this. A helper who is drawn has to be lucky once more, or it is drawn again: that makes half the chance.
    public static Pull Draw(long round, IEnumerable<Pull> all)
    {
        var some = Hopeful(all); if (some.Count == 0) return null;
        var p = some[Dice(round, 5, some.Count)];
        for (int k = 0; k < 40 && !p.Host && Dice(round, 1000 + k, 2) == 0; k++) p = some[Dice(round, 1100 + k, some.Count)];
        return p;
    }
    // Where the arrow is while they draw: k from 0 to 1, round and round, slower and slower, and at the end on the lucky one.
    public static int Arrow(int lucky, int count, double k)
    {
        int hops = count * Math.Max(2, 14 / count) + lucky;
        return (int)Math.Min(hops, Math.Floor((hops + .999) * (1 - Math.Pow(1 - Math.Max(0, Math.Min(1, k)), 2.2)))) % count;
    }

    // What comes with the giant.
    public static List<KeyValuePair<Species, int>> Share(long round)
    {
        Func<Rank, int, Species> one = (rank, which) => { var some = Species.All.Where(s => s.Rank == rank).ToArray(); return some[Dice(round, which, some.Length)]; };
        return new List<KeyValuePair<Species, int>> { new KeyValuePair<Species, int>(one(Rank.Rare, 3), 1), new KeyValuePair<Species, int>(one(Rank.Good, 4), 3) };
    }
}
