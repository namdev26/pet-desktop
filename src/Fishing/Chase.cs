using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

// One has got the giant and runs off with it on its head, all the others after it: some beg, some cry, some say it tastes of nothing.
// Who does what, when and where follows from the round and its clock, so it is the same chase on every screen.
class Chase
{
    enum Part { Beg, Cry, Tease }
    const double Drop = .55, Stop = 10.5, Turn = 5; // seconds: down to the ground, no further, from one side to the other
    const double Fast = 380; // as a cat runs on any other day, see Brain

    class Runner { public Pull Who; public RunnerWindow Window; public BubbleWindow Bubble; public Part Part; public Point From; public double X, Step, Late; public int Place; }

    readonly List<Runner> all = new List<Runner>(); // the lucky one first
    readonly double left, right, ground, zoom, reach;
    readonly long round;

    public Chase(HaulWindow scene)
    {
        round = Haul.Round; zoom = HaulWindow.Zoom;
        var lucky = Haul.Lucky;
        foreach (var p in new[] { lucky }.Concat(Haul.All.Where(p => p != lucky && (p.Up || Giant.Score(p) > 0))))
        {
            int i = all.Count;
            all.Add(new Runner { Who = p, Place = i, From = scene.Feet(p.Id), X = scene.Feet(p.Id).X, Part = (Part)((Giant.Dice(round, 40, 3) + i) % 3), Late = i == 0 ? 0 : .3 + .17 * i,
                Window = new RunnerWindow(Haul.Mine(p) ? null : p.Id, scene.CoatOf(p.Id), scene.NameOf(p.Id), i == 0 ? Giant.Fish(round).Shape : null, zoom, i * 1.7) });
        }
        double s = Program.Scale; var at = all[0].From;
        var a = F.Screen.FromPoint(new D.Point((int)(at.X * s), (int)(at.Y * s))).WorkingArea;
        left = a.Left / s + 120 * zoom; right = a.Right / s - 120 * zoom; ground = a.Bottom / s;
        double room = Math.Max(right - at.X, at.X - left); // off to where there is more of it, no further than it gets at that pace
        reach = (right - at.X >= at.X - left ? 1 : -1) * Math.Min(Fast * zoom * Turn * 2 / Math.PI, room);
    }

    public IEnumerable<Overlay> Windows { get { return all.Select(r => (Overlay)r.Window).Concat(all.Where(r => r.Bubble != null).Select(r => (Overlay)r.Bubble)); } }
    public void Close() { foreach (var r in all) { r.Window.Close(); if (r.Bubble != null) r.Bubble.Close(); } }

    static double Ease(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }

    // Back and forth.
    double Way(double c)
    {
        return all[0].From.X + reach * (.5 - .5 * Math.Cos(Math.PI * Math.Max(0, c - Drop) / Turn));
    }

    // c: seconds since it began
    public void Tick(double dt, double c)
    {
        double goal = Math.Max(left + Side(all.Count) * 90 * zoom, Math.Min(right - Side(all.Count) * 90 * zoom, Way(Stop))); // where they all end up
        foreach (var r in all)
        {
            double was = r.X, own = c - r.Late, x, y = ground;
            x = r.Place == 0 ? Way(Math.Min(c, Stop)) : Way(Math.Max(0, own) + .12 * Math.Sin(c * 1.9 + r.Place * 2));
            x = r.From.X + (x - r.From.X) * Ease((own - Drop) / .8);
            double spot = goal + (r.Place == 0 ? 0 : (r.Place % 2 == 1 ? -1 : 1) * (Side(r.Place) * 88 + 34) * zoom), halt = Ease((c - Stop - .1 * r.Place) / 1.1);
            x += (spot - x) * halt;
            x = was + Math.Max(-1.15 * Fast * zoom * dt, Math.Min(1.15 * Fast * zoom * dt, x - was)); // those behind catch up, but nobody flies
            double fall = Math.Min(1, c / Drop); y = r.From.Y + (ground - r.From.Y) * fall * fall - 60 * zoom * Math.Sin(Math.PI * fall);
            // a leap now and then, over the others when they meet
            double leap = (c + r.Place * .53 + Giant.Dice(round, 50 + r.Place, 100) / 100.0) % 4.6, up = c > Drop && c < Stop && leap < .6 ? 60 * zoom * Math.Sin(Math.PI * leap / .6) : 0;
            y -= up;
            r.X = x;
            double v = dt > 0 ? (x - was) / dt / zoom : 0; bool run = Math.Abs(v) > 8 || own > Drop + .8 && c < Stop, there = halt >= 1;
            var mood = c < Drop || up > 5 ? Mood.Jump : run ? Mood.Run : r.Place == 0 ? Mood.Happy : !there ? Mood.Sit : r.Part == Part.Tease ? Mood.Swat : r.Part == Part.Beg && Giant.Dice(round, 60 + r.Place, 2) == 0 ? Mood.Roll : Mood.Sit;
            bool west = Math.Abs(v) > 2 ? v < 0 : run ? r.Window.West : r.Place != 0 ? x > goal : r.Window.West;
            r.Step += Math.Abs(v) * dt * .084 / Math.Max(.2, Rig.StepSize(true, v));
            r.Window.Tick(dt, x, y, mood, r.Step, v, up, west, r.Part == Part.Cry && r.Place != 0);
            Speak(r, c, y);
        }
    }
    static int Side(int place) { return (place + 1) / 2; } // so many between it and the lucky one

    // Two at a time have something to say: the lucky one, and one after the other of the rest.
    void Speak(Runner r, double c, double y)
    {
        int turn = (int)(c / 2.6); double into = c - turn * 2.6; string words = null;
        if (into > .15 && into < 2.45 && c > .3)
        {
            if (r.Place == 0) { if (turn % 2 == 0) words = Pick(Lucky, turn); }
            else if (r.Place == 1 + (Giant.Dice(round, 70, all.Count) + turn) % (all.Count - 1)) words = Pick(r.Part == Part.Cry ? Cries : r.Part == Part.Tease ? Teases : Begs, turn);
        }
        if (words == null) { if (r.Bubble != null) { r.Bubble.Close(); r.Bubble = null; } return; }
        words = string.Format(words, all[0].Window.Whose);
        if (r.Bubble == null) r.Bubble = new BubbleWindow(words); else if (r.Bubble.Words != words) r.Bubble.Change(words);
        r.Bubble.Follow(r.X, y - r.Window.Tall * zoom);
    }
    string Pick(string[] from, int turn) { return from[(Giant.Dice(round, 80, from.Length) + turn) % from.Length]; }

    static readonly string[] Lucky = { "CỦA TUI HẾT!!!", "Đố bắt được nè~", "Hên thôi, hên thôi!", "Nặng quá mà vui quá!", "Tối nay ăn lẩu một mình!", "Đừng ganh tị nha~", "Ai biểu hông hên bằng tui!" },
        Begs = { "{0} ơi, chia miếng đuôi coi!", "Đứng lại đó!!!", "Tui kéo gãy lưng luôn mà!", "Tui là bạn thân của {0} nè!", "Cho ngửi thôi cũng được!", "Đổi hai con cá rô lấy cái đầu nha?", "Một miếng thôi, nhỏ xíu!" },
        Cries = { "Hu hu hu... lần nào cũng hụt", "Hông công bằng hu hu!", "Tui méc sếp đó hu hu", "Oaaa, cá của tui...", "Hu hu, tui hông thèm... thèm chớ!", "Số tui sao khổ vầy nè!" },
        Teases = { "Xí, cá đó hông ngon!", "Coi chừng mắc xương nha!", "Gian lận! Coi lại camera!", "Mốt tui câu con bự hơn!", "Lêu lêu, ôm cá hôi rình!", "{0} ăn hết là mập ú luôn!" };
}

class RunnerWindow : Overlay
{
    const double W = 300, Low = 40, High = 330, Bare = 206; // with the giant on its head it needs more room
    readonly Rig rig; readonly Coat coat; readonly string shape; readonly double zoom; readonly int seat = seats++; static int seats;
    public readonly string Whose;
    double high, step; public bool West;

    readonly string friend; // whose cat this is, null for our own
    protected override void RightClick() { if (friend != null) Guests.Menu(friend); else base.RightClick(); }

    public RunnerWindow(string friend, Coat coat, string owner, string shape, double zoom, double age) : base(false)
    {
        this.friend = friend;
        this.coat = coat; Whose = owner; this.shape = shape; this.zoom = zoom; rig = new Rig(age) { Alert = true };
        high = shape == null ? Bare : High;
        SetSize(W * zoom, high * zoom);
    }
    public double Tall { get { return shape == null ? -rig.HeadTop : 236; } } // of all it carries, over the ground

    public void Tick(double dt, double x, double y, Mood mood, double newStep, double v, double up, bool west, bool cry)
    {
        West = west; step = newStep; rig.Cry = cry;
        rig.Update(dt, mood, step, v, mood == Mood.Jump ? -200 : 0, west, new Vector(west ? -150 : 150, 0));
        MoveTo(x - W * zoom / 2, y - (high - Low) * zoom);
        if (!ShowKept() && Program.Due(false, seat)) Redraw();
        if (!Visible) Show();
    }

    protected override string Key { get { string pose = rig.Loop; return pose == null ? null : "chase" + coat.Look + pose + rig.Cry + shape; } }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(zoom, zoom)); dc.PushTransform(new TranslateTransform(W / 2, high - Low));
        dc.PushTransform(new TranslateTransform(-Art.W / 2, -Art.Floor)); rig.Draw(dc, coat, false); dc.Pop();
        if (shape != null)
        {
            // it lies across the head and rocks with the steps
            dc.PushTransform(new TranslateTransform(rig.HeadX * .7, rig.HeadTop - 22 + 5 * Math.Sin(step))); dc.PushTransform(new RotateTransform(7 * Math.Sin(step / 2)));
            dc.PushTransform(new ScaleTransform(West ? -.85 : .85, .85)); GiantArt.Draw(dc, shape, step / 2, 0); dc.Pop();
            dc.Pop(); dc.Pop();
        }
        dc.Pop(); dc.Pop();
    }
}
