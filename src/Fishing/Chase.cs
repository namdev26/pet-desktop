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
    const double Drop = .55, Stop = 10.5, Turn = 3.4; // seconds: down to the ground, no further, from one side to the other

    class Runner { public Pull Who; public RunnerWindow Window; public BubbleWindow Bubble; public Part Part; public Point From; public double X, Step, Late; public int Place; }

    readonly List<Runner> all = new List<Runner>(); // the lucky one first
    readonly double left, right, ground, zoom;
    readonly long round;

    public Chase(HaulWindow scene)
    {
        round = Haul.Round; zoom = HaulWindow.Zoom;
        var lucky = Haul.Lucky;
        foreach (var p in new[] { lucky }.Concat(Haul.All.Where(p => p != lucky && (p.Up || Giant.Score(p) > 0))))
        {
            int i = all.Count;
            all.Add(new Runner { Who = p, Place = i, From = scene.Feet(p.Id), X = scene.Feet(p.Id).X, Part = (Part)((Giant.Dice(round, 40, 3) + i) % 3), Late = i == 0 ? 0 : .3 + .17 * i,
                Window = new RunnerWindow(scene.CoatOf(p.Id), scene.NameOf(p.Id), Haul.Mine(p), i == 0 ? Giant.Fish(round).Shape : null, zoom, i * 1.7) });
        }
        double s = Program.Scale; var at = all[0].From;
        var a = F.Screen.FromPoint(new D.Point((int)(at.X * s), (int)(at.Y * s))).WorkingArea;
        left = a.Left / s + 120 * zoom; right = a.Right / s - 120 * zoom; ground = a.Bottom / s - 18; // room for the names
    }

    public IEnumerable<Overlay> Windows { get { return all.Select(r => (Overlay)r.Window).Concat(all.Where(r => r.Bubble != null).Select(r => (Overlay)r.Bubble)); } }
    public void Close() { foreach (var r in all) { r.Window.Close(); if (r.Bubble != null) r.Bubble.Close(); } }

    static double Ease(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }

    // Back and forth over the whole screen, away from the crowd at first.
    double Way(double c)
    {
        double start = Math.Acos(1 - 2 * Math.Max(0, Math.Min(1, (all[0].From.X - left) / (right - left))));
        return left + (right - left) * (.5 - .5 * Math.Cos(start + Math.PI * Math.Max(0, c - Drop) / Turn));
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
            double fall = Math.Min(1, c / Drop); y = r.From.Y + (ground - r.From.Y) * fall * fall - 60 * zoom * Math.Sin(Math.PI * fall);
            // a leap now and then, over the others when they meet
            double leap = (c + r.Place * .53 + Giant.Dice(round, 50 + r.Place, 100) / 100.0) % 2.3, up = c > Drop && c < Stop && leap < .5 ? 74 * zoom * Math.Sin(Math.PI * leap / .5) : 0;
            y -= up;
            r.X = x;
            double v = dt > 0 ? (x - was) / dt / zoom : 0; bool run = Math.Abs(v) > 40, there = halt >= 1;
            var mood = c < Drop || up > 5 ? Mood.Jump : run ? Mood.Run : r.Place == 0 ? Mood.Happy : !there ? Mood.Sit : r.Part == Part.Tease ? Mood.Swat : r.Part == Part.Beg && Giant.Dice(round, 60 + r.Place, 2) == 0 ? Mood.Roll : Mood.Sit;
            bool west = run ? v < 0 : r.Place != 0 ? x > goal : r.Window.West;
            r.Step += Math.Min(34 * dt, Math.Abs(v) * dt * .084);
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
    readonly Rig rig; readonly Coat coat; readonly string shape; readonly bool mine; readonly double zoom; readonly int seat = seats++; static int seats;
    public readonly string Whose;
    double high, low, step; public bool West;

    public RunnerWindow(Coat coat, string owner, bool mine, string shape, double zoom, double age) : base(true)
    {
        this.coat = coat; Whose = owner; this.mine = mine; this.shape = shape; this.zoom = zoom; rig = new Rig(age) { Alert = true };
        low = Math.Max(Low, 17 / zoom); // the name is as large under a small cat
        high = (shape == null ? Bare : High) + low - Low;
        SetSize(W * zoom, high * zoom);
    }
    public double Tall { get { return shape == null ? -rig.HeadTop : 236; } } // of all it carries, over the ground

    public void Tick(double dt, double x, double y, Mood mood, double newStep, double v, double up, bool west, bool cry)
    {
        West = west; step = newStep; rig.Cry = cry;
        rig.Update(dt, mood, step, v, mood == Mood.Jump ? -200 : 0, west, new Vector(west ? -150 : 150, 0));
        MoveTo(x - W * zoom / 2, y - (high - low) * zoom);
        if (!ShowKept() && Program.Due(false, seat)) Redraw();
        if (!Visible) Show();
    }

    protected override string Key { get { string pose = rig.Loop; return pose == null ? null : "chase" + coat.Look + pose + rig.Cry + shape + Whose; } }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(zoom, zoom)); dc.PushTransform(new TranslateTransform(W / 2, high - low));
        dc.PushTransform(new TranslateTransform(-Art.W / 2, -Art.Floor)); rig.Draw(dc, coat, false); dc.Pop();
        if (shape != null)
        {
            // it lies across the head and rocks with the steps
            dc.PushTransform(new TranslateTransform(rig.HeadX * .7, rig.HeadTop - 22 + 5 * Math.Sin(step))); dc.PushTransform(new RotateTransform(7 * Math.Sin(step / 2)));
            dc.PushTransform(new ScaleTransform(West ? -.85 : .85, .85)); GiantArt.Draw(dc, shape, step / 2, 0); dc.Pop();
            dc.Pop(); dc.Pop();
        }
        double px = 1 / zoom; var f = HaulWindow.Set(Whose, 11 * px, HaulWindow.Ink);
        dc.DrawRoundedRectangle(shape == null ? HaulWindow.White : HaulWindow.Lit, mine ? HaulWindow.Edge : HaulWindow.Fine, new Rect(-f.Width / 2 - 5 * px, -2, f.Width + 10 * px, 17 * px), 9, 9);
        dc.DrawText(f, new Point(-f.Width / 2, -2 + 8.5 * px - f.Height / 2));
        dc.Pop(); dc.Pop();
    }
}
