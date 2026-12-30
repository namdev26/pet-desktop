using System;
using System.Collections.Generic;
using System.Linq;

// The giant fish on this computer: when it is there, what I do about it, and what comes out. The rules are in Giant.
static class Haul
{
    public enum Stage { Gather, Pull, Won, Lost, Nobody }

    public static long Round { get; private set; } // 0 when there is none
    public static Stage Now { get; private set; }
    public static double Since { get; private set; } // seconds since the pulling began, before that below zero
    public static double Ended { get; private set; } // when it was won or lost, on the same clock
    public static List<Pull> All { get; private set; } // everybody in it, in the same order on every computer
    public static double Done { get { double d = Giant.Done(All); return Giant.Hopeful(All).Count > 1 ? d : Math.Min(.85, d); } } // too heavy for one
    static bool shared; // the lucky one has got it
    public static long Paid; // the last one I got my share of, so that a restart does not pay twice

    static HaulWindow window;
    static Chase chase;
    static long over; // the last one that is over for me
    static Pull me, told; // what I do, and what the others know of it
    static double toldAt, effort, idle = 99;

    static bool joined; // nobody has to: who does not press the button fishes on, or does whatever it did
    const double Wait = 25, Late = 10; // seconds: it stays this long for somebody to come, and nobody is let in so shortly before the end
    static bool Joined { get { return All != null && All.Any(Mine); } }
    public static bool CanJoin { get { return !joined && (Now == Stage.Gather || Now == Stage.Pull && Since < Giant.Length - Late); } }
    public static void Join() { if (!CanJoin) return; joined = true; me.Helper = !Fishing.On; }
    static bool Able { get { return Guests.Online && Guests.Cloud.Connected && !Program.Away && !Scenes.Meeting && !Scenes.GoingHome; } }

    // It is on the screen, and all who pull are in there.
    public static bool Busy { get { return Shown && Joined; } } // my cat is in there
    public static bool Shown { get { return window != null && window.Visible || chase != null; } }
    public static bool Has(CatWindow c)
    {
        if (!Shown || c.Mind.Note != null || c.Mind.Mood == Mood.Held) return false;
        return c.Friend != null ? All.Any(p => p.Id == c.Friend) : c.Coat == Guests.MyCoat && Joined;
    }
    public static IEnumerable<Overlay> Windows { get { return chase != null ? chase.Windows : Shown ? new Overlay[] { window } : new Overlay[0]; } }

    public static void Tick(double dt, bool touched)
    {
        idle = touched ? 0 : idle + dt;
        double now = Guests.Cloud.Now / 1000.0;
        if (Round == 0)
        {
            if (!Able) return;
            long round = Giant.Planned(now);
            if (round == 0 || round == over) return;
            Begin(round);
        }
        Since = now - Round;
        bool pulls = joined && idle < 2;
        if (Now == Stage.Gather && Since < 0 && joined && idle < 60) me.Awake = true;
        if (Now == Stage.Pull && pulls && Since < Giant.Length) effort = Math.Min(Giant.Length - 1, effort + dt);
        me.Effort = (int)effort; me.Active = Now <= Stage.Pull && pulls;
        // nothing has to be clicked: who is at work when they call heaves along
        int call = Calling; bool heaves = call >= 0 && pulls && !Heaved(me, call);
        if (heaves) me.Heaves |= 1 << call;
        if (joined) Tell(heaves);
        // of mine only what the others know as well, or it could be enough here and never there
        All = Giant.Everybody(Guests.Cloud.Pulls(Round).Where(p => p.Id != me.Id).Concat(joined ? new[] { told ?? me } : new Pull[0]), Guests.Anglers);
        Step();
        if (Round == 0) return;

        bool show = Able && Now != Stage.Nobody && (All.Count > 0 || Now <= Stage.Pull && Guests.Cloud.Friends().Any(Guests.Alive)); // nobody comes to one who is alone
        if (show && window == null && !(Now == Stage.Won && After > Giant.Chase)) window = new HaulWindow();
        if (window == null) return;
        if (chase == null && show && Now == Stage.Won && After > Giant.Chase && Lucky != null) chase = new Chase(window);
        if (chase != null) { window.Visible = false; if (show) chase.Tick(dt, After - Giant.Chase); else Stop(); return; }
        if (window.Visible != show) { window.Visible = show; if (show) window.Raise(); }
        if (show) window.Tick(dt);
    }

    static void Begin(long round)
    {
        Round = round; Now = Stage.Gather; effort = 0; toldAt = 0; shared = false;
        // was here before, and the app was started again
        var before = Guests.Cloud.Pulls(round).FirstOrDefault(p => p.Id == Guests.Cloud.Id);
        told = before; joined = before != null;
        me = new Pull { Id = Guests.Cloud.Id, Round = round, Joined = true, Helper = joined && before.Helper };
        if (before != null) { effort = me.Effort = before.Effort; me.Heaves = before.Heaves; me.Awake = before.Awake; }
        All = new List<Pull>();
    }

    static void Step()
    {
        if (Now == Stage.Gather && Since >= 0) Now = Stage.Pull;
        if (Now == Stage.Pull && Since > Wait && All.Count == 0) Now = Stage.Nobody;
        if (Now == Stage.Pull)
        {
            if (Done >= 1) { Now = Stage.Won; Ended = Since; }
            else if (Since > Giant.Length + Giant.Tally) { Now = Stage.Lost; Ended = Since; }
        }
        if (Now == Stage.Won && !shared && Since > Ended + 2) { shared = true; if (Lucky != null) Throne.Crown(Lucky.Id, Giant.Fish(Round)); Reward(); } // by now all of them have won and nobody sends any more
        if (Now == Stage.Nobody || Now == Stage.Won && After > Giant.Over || Now == Stage.Lost && After > Giant.Away || Since > 300 || Since < -300) End();
    }

    static void End()
    {
        over = Round; Round = 0;
        Stop();
        if (window != null) { window.Close(); window = null; }
    }
    static void Stop() { if (chase != null) { chase.Close(); chase = null; } }

    static void Reward()
    {
        if (Lucky == null || !Mine(Lucky) || Round == Paid) return;
        Paid = Round;
        Fishing.Game.Haul(Giant.Fish(Round), Giant.Weight(Round), Giant.Share(Round));
        Fishing.Keep();
    }
    public static double After { get { return Since - Ended; } } // since it was won or lost
    public static Pull Lucky { get { return Giant.Lucky(Round, All); } }
    public static bool Mine(Pull p) { return p.Id == me.Id; }

    public static int Calling { get { return Now == Stage.Pull ? Giant.Calling(Round, Since) : -1; } }
    public static bool Heaved(Pull p, int call) { return (p.Heaves >> call & 1) == 1; }

    // Only when there is something new, and not more often than that is seen.
    static void Tell(bool atOnce)
    {
        bool same = told != null && told.Effort == me.Effort && told.Heaves == me.Heaves && told.Active == me.Active && told.Awake == me.Awake;
        if (same || Now > Stage.Pull || !atOnce && Program.Now - toldAt < (Since >= Giant.Length ? .3 : 1.5)) return;
        told = new Pull { Id = me.Id, Round = Round, Joined = true, Helper = me.Helper, Effort = me.Effort, Heaves = me.Heaves, Active = me.Active, Awake = me.Awake };
        toldAt = Program.Now;
        Guests.Cloud.Send(told);
    }
}
