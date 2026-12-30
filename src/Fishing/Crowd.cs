using System;
using System.Linq;
using System.Windows.Threading;

// When one lands something the others laugh, tease or turn green, those at a pond of their own as well.
// Every computer does this for itself, from what friends show anyway: nothing more is sent.
static class Crowd
{
    static readonly Random rnd = new Random();
    static double quietUntil; // six friends land a fish a minute each, that must not become a noise

    // who: the cat that caught it, null for the one at my own pond.
    public static void See(Brain who, string name, Species fish)
    {
        bool big = fish.Rank == Rank.Junk || fish.Rank >= Rank.Rare, legend = fish.Rank == Rank.Legend;
        if (Program.Away || Scenes.Meeting || Scenes.GoingHome || Scenes.Blocking || !legend && Program.Now < quietUntil - (big ? 25 : 0) || !big && rnd.NextDouble() > .4) return;
        var others = Program.Everyone.Select(c => c.Mind).Where(m => m != who && m.Free && m.Mood != Mood.Sleep && m.Mood != Mood.Box && m.Mood != Mood.Eat).OrderBy(m => rnd.Next()).ToList();
        bool pond = who != null && Fishing.Busy;
        if (others.Count == 0 && !pond) return;
        quietUntil = Program.Now + 40;

        if (who != null) who.Tell(fish.Name + "! " + fish.Say, 6);
        // everybody laughs, two have something to say
        int speak = 2;
        if (pond && rnd.Next(others.Count + 1) < speak) { speak--; var words = Line(fish, name); Later(1.2, () => Fishing.Laugh(words)); }
        else if (pond) Later(1.2, () => Fishing.Laugh(null));
        for (int i = 0; i < others.Count; i++)
        {
            var m = others[i]; string words = i < speak ? Line(fish, name) : null;
            Later(1 + i * .5, () =>
            {
                if (!m.Free) return;
                if (who != null) m.Left = who.X < m.X;
                if (legend && m.Wear == Prop.None) { m.Race(2, words ?? "Yeahhh!"); return; } // once around the pond, and once more
                m.Stay(m.Wear == Prop.Rod || rnd.Next(3) > 0 ? Mood.Happy : Mood.Roll, words == null ? 3 : 6, words);
            });
        }
        if (fish.Rank != Rank.Junk) return;
        string back = Mimic.Pick(rnd, Laughs.Back);
        Later(6.5, () => { if (who == null) Fishing.Answer(back); else if (!who.Out && who.Note == null) who.Tell(back, 5); });
    }

    static string Line(Species fish, string name) { return string.Format(Mimic.Pick(rnd, Laughs.At(fish)), name); }

    static void Later(double seconds, Action act)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        t.Tick += delegate { t.Stop(); if (!Program.Away && !Scenes.Meeting && !Scenes.GoingHome) act(); };
        t.Start();
    }
}
