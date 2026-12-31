using System;
using System.Linq;

// What happens with every refresh of the screen.
static partial class Program
{
    static double refreshed, last; // when the screen was last refreshed, and when the cats last moved
    static double drawn; // the manager
    static double work, judged;
    public static double Strain = 1; // 1 on a computer that keeps up, up to 4 on one that does not
    // Whether it is time for a new pose, that is with every second screen refresh, or every third when hardly anything moves.
    // Counted in refreshes, not in seconds: a time that falls between two of them is a missed one, 25 poses a second became 15 that way.
    // The windows take turns by their seat, so that a crowd is not drawn all in the same moment.
    public static bool Due(bool calm, int seat) { return (frame + seat) % Math.Max(1, (int)Math.Round((calm ? .05 : .033) * Strain / beat)) == 0; }
    static int frame;
    static double beat = 1 / 60.0; // seconds from one refresh to the next, on average

    static void Frame()
    {
        double now = refreshed; // not the time by now: how long this had to wait for its turn would show as an uneven step
        if (now - last < .0085) return; // 60 to 75 a second
        double dt = Math.Min(.05, now - last);
        last = now; beat += (dt - beat) * .05;
        if (++frame % 2 == 0) { manager.Tick(Math.Min(.05, now - drawn)); drawn = now; }
        Fishing.Tick(dt);
        if (hidden || away) { Fishing.Adorn(dt, false); Weather.Stop(); return; }
        global::World.Expire(now);
        foreach (var c in Everyone.ToArray()) c.Tick(dt);
        Fishing.Adorn(dt, true);
        Weather.Tick(dt);
        foreach (var t in things.ToArray()) { t.Tick(dt); if (t.Thing.Gone) { things.Remove(t); Brain.Things.Remove(t.Thing); t.Close(); } }
        foreach (var m in messes.ToArray()) if (!m.Tick(dt)) { messes.Remove(m); m.Close(); }
        if (now - judged > 1) Judge(now);
        spots = Everyone.SelectMany(c => c.Windows).Concat(things).Concat(Fishing.Windows).Concat(Weather.Windows).Select(c => c.Spot).ToArray();
    }

    // Is this computer keeping up? The strain goes up when drawing takes a third of the time of one processor, or a bit more where there are plenty, and slowly down again.
    static void Judge(double now)
    {
        double load = (Painter.Busy - work) / (now - judged);
        work = Painter.Busy; judged = now;
        double most = .2 + .15 * Painter.Hands;
        if (load > most) Strain = Math.Min(4, Strain * 1.3); else if (load < most * .75) Strain = Math.Max(1, Strain * .9);
    }
}
