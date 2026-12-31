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
    public static double Done { get { return Giant.Done(All); } }
    static bool shared; // the lucky one has got it
    public static long Paid; // the last one I got my share of, so that a restart does not pay twice

    static HaulWindow window;
    static Chase chase;
    static long over; // the last one that is over for me
    static Pull me, told; // what I do, and what the others know of it
    static double toldAt, effort, idle = 99;

    static bool joined; // nobody has to: who does not press the button fishes on, or does whatever it did
    static int winner; // see Giant.Hash, as the host says
    const double Late = 10; // seconds: nobody is let in so shortly before the end
    static bool Joined { get { return All != null && All.Any(Mine); } }
    // At whose pond it is. Two can think it is theirs when they do not know each other: then it is the first.
    public static Pull Host { get { return All == null ? null : Giant.First(Round, All.Where(p => p.Host)); } }
    public static bool CanJoin { get { return !joined && !me.Host && Host != null && (Now == Stage.Gather || Now == Stage.Pull && Since < Giant.Length - Late); } }
    public static void Join() { if (CanJoin) joined = me.Joined = true; }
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
        var others = Guests.Cloud.Pulls(Round).Where(p => p.Id != me.Id).ToList();
        if (Now == Stage.Gather) Elect(others);
        bool pulls = me.In && idle < 2;
        if (Now == Stage.Gather && Since < 0 && me.In && idle < 60) me.Awake = true;
        if (Now == Stage.Pull && pulls && Since < Giant.Length) effort = Math.Min(Giant.Length - 1, effort + dt);
        me.Effort = (int)effort; me.Active = Now <= Stage.Pull && pulls;
        // nothing has to be clicked: who is at work when they call heaves along
        int call = Calling; bool heaves = call >= 0 && pulls && !Heaved(me, call);
        if (heaves) me.Heaves |= 1 << call;
        Tell(heaves);
        // of mine only what the others know as well
        All = Giant.Everybody(others.Concat(me.In ? new[] { told != null && told.In == me.In && told.Host == me.Host ? told : me } : new Pull[0]), Guests.Anglers);
        Step();
        if (Round == 0) return;

        bool show = Able && Now != Stage.Nobody && Host != null;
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
        told = before; winner = 0;
        me = new Pull { Id = Guests.Cloud.Id, Round = round };
        if (before != null) { effort = me.Effort = before.Effort; me.Heaves = before.Heaves; me.Awake = before.Awake; me.Offers = before.Offers; me.Host = before.Host; me.Joined = before.Joined; me.King = before.King; me.Ago = before.Ago; }
        else Throne.Announce(me);
        joined = me.Joined;
        All = new List<Pull>();
    }

    // Who is fishing at the desk offers the own pond. A few seconds later everybody has heard of all of them, and it bites at one.
    static void Elect(List<Pull> others)
    {
        if (Since < Giant.Offer && Fishing.Busy && idle < 60) me.Offers = true;
        if (me.Offers && !joined && Since >= Giant.Choose && Since < Giant.Settled) me.Host = Giant.First(Round, others.Where(p => p.Offers || p.Host).Concat(new[] { me })) == me;
    }

    static void Step()
    {
        var host = Host;
        if (Now == Stage.Gather && Since >= 0) Now = host != null ? Stage.Pull : Stage.Nobody; // nobody is fishing
        if (Now == Stage.Pull)
        {
            if (me.Host && Done >= 1) { winner = me.King = Giant.Hash(Giant.Draw(Round, All).Id); me.Ago = 0; Tell(true); }
            else if (!me.Host && host != null && host.Ago == 0) winner = host.King;
            if (winner != 0) { Now = Stage.Won; Ended = Since; }
            else if (Since > Giant.Length + Giant.Tally * (me.Host ? 1 : 2)) { Now = Stage.Lost; Ended = Since; }
        }
        if (Now == Stage.Won && !shared && After > 2) { shared = true; Reward(); }
        if (Now == Stage.Won && After > Giant.Known) Throne.Crown(Giant.SlotOf(Round), winner); // not before it is known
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
        if (Account.Ready) Account.Giant(Round); else Fishing.Game.Haul(Giant.Fish(Round), Giant.Weight(Round), Giant.Share(Round));
        Fishing.Keep();
    }
    public static double After { get { return Since - Ended; } } // since it was won or lost
    public static Pull Lucky { get { return winner == 0 ? null : All.FirstOrDefault(p => Giant.Hash(p.Id) == winner); } } // null as well when it is nobody I know
    public static bool Mine(Pull p) { return p.Id == me.Id; }

    public static int Calling { get { return Now == Stage.Pull ? Giant.Calling(Round, Since) : -1; } }
    public static bool Heaved(Pull p, int call) { return (p.Heaves >> call & 1) == 1; }

    // Only when there is something new, and not more often than that is seen. Who has won is said again until all have heard it.
    static void Tell(bool atOnce)
    {
        if (!me.Offers && !me.In) return;
        bool turned = told == null || told.Host != me.Host || told.Joined != me.Joined || told.King != me.King || told.Ago != me.Ago, again = me.Host && Now == Stage.Won && After < Giant.Known;
        bool same = !turned && told.Effort == me.Effort && told.Heaves == me.Heaves && told.Active == me.Active && told.Awake == me.Awake;
        if (Now > Stage.Pull && !again || same && !again || !atOnce && !turned && Program.Now - toldAt < (Since >= Giant.Length ? .3 : 1.5)) return;
        told = new Pull { Id = me.Id, Round = Round, Offers = me.Offers, Host = me.Host, Joined = me.Joined, King = me.King, Ago = me.Ago, Effort = me.Effort, Heaves = me.Heaves, Active = me.Active, Awake = me.Awake };
        toldAt = Program.Now;
        Guests.Cloud.Send(told);
    }
}
