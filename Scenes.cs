using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using D = System.Drawing;
using F = System.Windows.Forms;

// Plays the scenes of the working day with the cats that are there.
static class Scenes
{
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Bounds r);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);

    public static Office Office = new Office();
    public static volatile bool Meeting;
    static readonly Random rnd = new Random();
    static double blockedUntil; // cats lie in the way until petted
    static double nextLook;
    public static double Idle; // seconds since the user did something
    static int lastPid; static string lastName = "";
    static DateTime homeAt;
    static int wayHome; static double end; // of the race home: 1 to the right, -1 to the left, 0 not known yet

    static List<Brain> Free { get { return Program.cats.Select(c => c.Mind).Where(c => c.Free).ToList(); } }

    // For going home the cats of friends come along. Our own stand in front.
    static List<Brain> Crew { get { return Program.Everyone.Select(c => c.Mind).Where(c => c.Free).ToList(); } }
    public static bool GoingHome { get; private set; } // from lining up until they are back

    static void Later(double seconds, Action act)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        t.Tick += delegate { t.Stop(); act(); };
        t.Start();
    }

    public static void Start()
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        t.Tick += delegate { Look(); };
        t.Start();
    }

    static void Look()
    {
        if (Program.Now > nextLook)
        {
            nextLook = Program.Now + 3;
            bool was = Meeting;
            Meeting = Office.On && Office.InMeeting();
            if (was && !Meeting) Later(3, () => One(Office.After("meeting", rnd)));
        }
        var input = new LastInput { Size = 8 };
        GetLastInputInfo(ref input);
        double idle = Idle = (Environment.TickCount - input.Time) / 1000.0;
        if (Blocking && (idle > 120 || Program.Now > blockedUntil)) Unblock(idle > 120);

        IntPtr window = GetForegroundWindow();
        int pid;
        GetWindowThreadProcessId(window, out pid);
        if (pid != lastPid)
        {
            lastPid = pid;
            try { using (var p = Process.GetProcessById(pid)) lastName = p.ProcessName; }
            catch (ArgumentException) { lastName = ""; } // closed in the meantime
            catch (InvalidOperationException) { lastName = ""; }
        }
        var title = new StringBuilder(300);
        GetWindowText(window, title, 300);
        var scene = Office.Step(DateTime.Now, lastName, title.ToString(), idle);
        if (Program.Away || Meeting) return; // reminders wait until it is over
        if (scene != null) { Play(scene.Value); return; }
        var due = Office.Due(DateTime.Now, idle);
        if (due != null) waiting.Add(new Note { Text = due.Text, Time = Office.Show(due.At), From = due });
        Deliver();
    }

    static string Line(Scene s) { return Office.Line(s, rnd); }

    // One cat comes to where the user looks and says it.
    static Brain One(string words)
    {
        if (Program.Away) return null;
        Point spot = Program.ChatSpot();
        var cat = Free.OrderBy(c => c.Reaches(spot) ? 0 : 1).ThenBy(c => Math.Abs(c.X - spot.X) + Math.Abs(c.Y - spot.Y)).FirstOrDefault();
        if (cat == null) return null;
        Raise(cat);
        cat.MockAt(spot, words);
        return cat;
    }
    static readonly List<Note> waiting = new List<Note>(); // for a cat to have its paws free

    public static void Remind(string words)
    {
        if (waiting.Any(n => n.Text == words) || Program.cats.Any(c => c.Mind.Note != null && c.Mind.Note.Text == words)) return; // is up already
        waiting.Add(new Note { Text = words, Time = Office.Show(DateTime.Now.TimeOfDay) });
        Deliver();
    }

    // From a friend, brought by the friend's own cat when that is here.
    public static void Remind(Note note, Brain carrier) { note.Carrier = carrier; waiting.Add(note); Deliver(); }

    // The nearest cat comes and holds the message up until it is clicked.
    static void Deliver()
    {
        if (Program.Away) return;
        var note = waiting.FirstOrDefault(n => Free.Count > 0 || n.Carrier != null && n.Carrier.Free);
        if (note == null) { if (waiting.Count > 0) Fishing.GetUp(20); return; } // the only cat is fishing: it brings the message first
        waiting.Remove(note);
        Point spot = Program.ChatSpot();
        var cat = note.Carrier != null && note.Carrier.Free ? note.Carrier : Free.OrderBy(c => c.Dog ? 1 : 0).ThenBy(c => Math.Abs(c.X - spot.X) + Math.Abs(c.Y - spot.Y)).FirstOrDefault();
        if (cat == null) { waiting.Insert(0, note); note.Carrier = null; return; }
        global::World.SetPerch("note" + cat.GetHashCode(), new Ledge(spot.X - 90, spot.X + 90, spot.Y), double.MaxValue);
        Raise(cat);
        cat.Send(spot, Mood.Sit, 3, null);
        cat.Note = note;
        if (note.Who != null && !cat.Dog) Voice.Meow();
    }

    // The user has read it.
    public static void Read(Brain cat)
    {
        var note = cat.Note;
        if (note == null) return; // clicked twice
        cat.Note = null;
        global::World.DropPerch("note" + cat.GetHashCode());
        if (note.From != null) { note.From.Showing = false; note.From.Done = DateTime.Today; Program.SaveNotes(); }
        cat.Set(Mood.Happy, 2.2);
        cat.Say(Mimic.Pick(rnd, "Ok nha!", "Nhớ đó!", "Rừ rừ~", "Giỏi!"), 1);
        if (note.Open != null) note.Open();
    }

    // Its cat was sent away before the message was read.
    public static void HandOver(Brain cat)
    {
        if (cat.Note == null) return;
        cat.Note.Carrier = null;
        waiting.Insert(0, cat.Note);
        cat.Note = null;
        global::World.DropPerch("note" + cat.GetHashCode());
    }

    static void Raise(Brain cat) { foreach (var c in Program.Everyone) if (c.Mind == cat) c.Raise(); }

    static Rect Screen()
    {
        var a = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        return new Rect(a.X / Program.Scale, a.Y / Program.Scale, a.Width / Program.Scale, a.Height / Program.Scale);
    }
    // The race home: from the outer edge on the side where the user looks to the far end of the last screen.
    static void Track(out Ledge from, out double end, out int way)
    {
        var floors = Program.World.Floors.OrderBy(f => f.X1).ToArray();
        double mouse = Program.Mouse.X;
        bool left = Math.Abs(mouse - floors.First().X1) <= Math.Abs(floors.Max(f => f.X2) - mouse);
        from = left ? floors.First() : floors.OrderBy(f => f.X2).Last();
        end = left ? floors.Max(f => f.X2) - Brain.Margin : floors.First().X1 + Brain.Margin;
        way = left ? 1 : -1;
    }

    static bool rehearsing;

    // The whole scene now, at the user's wish. Going home counts down from 15 seconds.
    public static void Rehearse(Scene scene)
    {
        if (Program.Away || rehearsing) return;
        if (scene == Scene.Home) Fishing.GetUp(5);
        if ((scene == Scene.Home ? Crew : Free).Count == 0) return;
        if (scene != Scene.Home) { Play(scene); return; }
        rehearsing = true;
        homeAt = DateTime.Now.AddSeconds(15);
        Play(Scene.PackUp);
        Later(15, () => Play(Scene.Home));
        Later(43, () => rehearsing = false);
    }

    public static void Play(Scene scene)
    {
        if (scene == Scene.PackUp || scene == Scene.Home) Fishing.GetUp(5); // the one at the pond comes along
        var cats = scene == Scene.PackUp ? Crew : Free;
        if (cats.Count == 0 && scene != Scene.Home) return; // for going home the cats are standing in line, not free
        var s = Screen();
        double gap = Math.Max(46, 125 * Brain.Size);
        switch (scene)
        {
            case Scene.Monday:
                for (int i = 0; i < cats.Count; i++) { var c = cats[i]; Later(.3 + i * .9, () => c.Stay(Mood.Sleep, 14, Line(scene))); }
                break;
            case Scene.Arrive: Remind(Office.Notes[0]); break;
            case Scene.BackToWork: Remind(Office.Notes[2]); break;
            case Scene.Lunch:
                if (Office.Notes[1] != "") Remind(Office.Notes[1]);
                foreach (var c in Free) { var runner = c; Later(rnd.NextDouble(), () => { if (runner.Free) runner.Race(6, Line(scene)); }); }
                break;
            case Scene.Yawns:
                for (int i = 0; i < cats.Count; i++) { var c = cats[i]; Later(i * 1.1, () => c.Stay(Mood.Yawn, 3.2, Line(scene))); }
                break;
            case Scene.Payday:
                for (int i = 0; i < 8; i++) Later(i * .3, Program.DropFish);
                foreach (var c in cats.Take(3)) c.Tell(Line(scene), 7);
                break;
            case Scene.PackUp:
                if (!rehearsing) homeAt = DateTime.Today + Office.End;
                double wait = (homeAt - DateTime.Now).TotalSeconds + 6;
                Ledge line; double far; int way;
                Track(out line, out far, out way);
                wayHome = way; end = far;
                GoingHome = true;
                gap = Math.Min(gap, (line.X2 - line.X1 - 120) / Math.Max(1, cats.Count - 1)); // everybody fits
                for (int i = 0; i < cats.Count; i++)
                {
                    // the first stands in front, the last with its back to the edge
                    double x = way > 0 ? line.X1 + 60 + (cats.Count - 1 - i) * gap : line.X2 - 60 - (cats.Count - 1 - i) * gap;
                    cats[i].Wear = Prop.Backpack;
                    cats[i].Send(new Point(x, line.Y), Mood.Sit, wait, null, way < 0);
                }
                CountDown(cats[0]);
                Later(wait + 80, ComeBack); // also when a call or a full screen app kept them from leaving
                break;
            case Scene.Home:
                if (Office.Notes[3] != "" && Program.cats.Count > 0)
                {
                    // the first in line breaks ranks to say it
                    Program.cats[0].Mind.Dismiss();
                    Remind(Office.Notes[3]);
                }
                if (wayHome == 0) { Ledge start; Track(out start, out end, out wayHome); } // nobody lined up
                double goal = end;
                GoingHome = true;
                var all = Program.Everyone.Select(x => x.Mind).ToList();
                int clumsy = all.Count > 1 ? rnd.Next(1, all.Count) : -1;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    int k = i;
                    if (c.Note != null) continue; // stays behind with its message
                    c.Wear = Prop.Backpack;
                    double haste = .88 + .3 * rnd.NextDouble();
                    Later(i * .22, () => c.Leave(goal, Line(scene), haste, k == clumsy ? c.X + (goal - c.X) * (.3 + .3 * rnd.NextDouble()) : (double?)null));
                    if (k % 2 == 1 && k != clumsy) Later(4.5 + i * .4, () => { if (!c.Out && c.Wear == Prop.Backpack) c.Tell(Office.After("run", rnd), 5); });
                }
                wayHome = 0;
                if (!rehearsing) Guests.WentHome = DateTime.Now;
                Later(rehearsing ? 26 : 90, ComeBack);
                break;
            case Scene.Excel:
                Bounds w;
                GetWindowRect(GetForegroundWindow(), out w);
                var middle = new Point((w.Left + w.Right) / 2 / Program.Scale, (w.Top + (w.Bottom - w.Top) * .55) / Program.Scale);
                global::World.SetPerch("scene", new Ledge(middle.X - 200, middle.X + 200, middle.Y), Program.Now + 13);
                Raise(cats[0]);
                cats[0].Send(middle, Mood.Roll, 9, Line(scene));
                break;
            case Scene.Boss:
                var boss = One(Line(scene));
                if (boss == null) break;
                boss.Wear = Prop.Tie;
                Later(8, () => { if (boss.Free) boss.MockAt(Program.ChatSpot(), Line(scene)); });
                Later(16, () => { if (boss.Free) boss.MockAt(Program.ChatSpot(), Line(scene)); });
                Later(25, () => boss.Wear = Prop.None);
                break;
            case Scene.Stretch:
                blockedUntil = Program.Now + 600;
                double y = s.Top + s.Height * .55, width = (cats.Count - 1) * gap;
                global::World.SetPerch("scene", new Ledge(s.Left + 20, s.Right - 20, y), blockedUntil + 1);
                for (int i = 0; i < cats.Count; i++)
                {
                    Raise(cats[i]);
                    cats[i].Send(new Point(s.Left + s.Width / 2 - width / 2 + i * gap, y), i % 2 == 0 ? Mood.Sit : Mood.Roll, 600, null);
                }
                string plea = Office.After("stretch", rnd);
                var speaker = cats[cats.Count / 2];
                Later(1.6, () => { if (Blocking) speaker.Tell(plea, 600); });
                break;
            default:
                One(Line(scene));
                break;
        }
    }

    static void CountDown(Brain leader)
    {
        double left = (homeAt - DateTime.Now).TotalSeconds;
        if (left <= 0) return;
        int seconds = (int)Math.Ceiling(left);
        leader.Tell(seconds <= 10 ? seconds + "!" : "Còn " + seconds / 60 + ":" + (seconds % 60).ToString("00"), 1.6);
        Later(Math.Max(.05, left - (seconds - 1) + .02), () => CountDown(leader)); // right when the next second begins
    }

    static void ComeBack()
    {
        var s = Screen();
        bool first = true;
        foreach (var c in Program.cats.ToList())
        {
            if (c.Mind.Fishing) continue;
            c.Mind.Wear = Prop.None;
            if (!c.Mind.Out) { c.Mind.StopLeaving(); continue; }
            c.Mind.Return(s.Left + s.Width * (.1 + .8 * rnd.NextDouble()), s.Top - 80);
            if (!Program.Away) c.Show();
            if (first) { var m = c.Mind; Later(2.5, () => m.Tell(Office.After("home", rnd), 8)); }
            first = false;
        }
        if (!GoingHome) return;
        GoingHome = false;
        Guests.ComeBack();
    }

    public static bool Blocking { get { return blockedUntil > 0; } }

    // A cat was petted. True when that was what the cats lying in the way were waiting for.
    public static bool Petted()
    {
        if (!Blocking) return false;
        Unblock(false);
        return true;
    }

    static void Unblock(bool wentAway)
    {
        blockedUntil = 0;
        global::World.DropPerch("scene");
        bool first = true;
        foreach (var c in Program.cats) { if (c.Mind.Out) continue; c.Mind.Drop(); c.Mind.WordsLeft = 0; if (first) c.Mind.Tell(wentAway ? "Đi thiệt luôn, giỏi!" : Office.After("petted", rnd), 7); first = false; }
    }
}
